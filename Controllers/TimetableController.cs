using CampusConnect.API.Data;
using CampusConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.API.Controllers;

[ApiController, Route("api/timetable")]
public class TimetableController(AppDbContext db) : ControllerBase
{
    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Get([FromQuery]int? dayOfWeek=null, [FromQuery]int? courseId=null)
    {
        var q=db.TimetableEntries.AsNoTracking().Where(t=>t.Course.IsActive);
        if(dayOfWeek.HasValue) q=q.Where(t=>t.DayOfWeek==dayOfWeek.Value);
        if(courseId.HasValue) q=q.Where(t=>t.CourseId==courseId.Value);
        return Ok(await q.OrderBy(t=>t.DayOfWeek).ThenBy(t=>t.StartTime).Select(t=>new {t.Id,t.CourseId,CourseCode=t.Course.Code,CourseTitle=t.Course.Title,t.DayOfWeek,t.StartTime,t.EndTime,t.Room,Instructor=t.InstructorOverride??t.Course.Instructor}).ToListAsync());
    }
    [HttpPost, Authorize(Roles="Admin")]
    public async Task<IActionResult> Create(CreateTimetableRequest r)
    {
        if(r.EndTime<=r.StartTime)return BadRequest(new {message="EndTime must be later than StartTime."});
        if(!await db.Courses.AnyAsync(c=>c.Id==r.CourseId))return BadRequest(new {message="CourseId does not exist."});
        var overlap=await db.TimetableEntries.AnyAsync(t=>t.DayOfWeek==r.DayOfWeek && t.Room==r.Room && r.StartTime<t.EndTime && r.EndTime>t.StartTime);
        if(overlap)return Conflict(new {message="This room already has a class in that time slot."});
        var e=new TimetableEntry{CourseId=r.CourseId,DayOfWeek=r.DayOfWeek,StartTime=r.StartTime,EndTime=r.EndTime,Room=r.Room.Trim(),InstructorOverride=r.InstructorOverride?.Trim()};
        db.TimetableEntries.Add(e);await db.SaveChangesAsync();return Created("/api/timetable",e);
    }
    [HttpPut("{id:int}"), Authorize(Roles="Admin")]
    public async Task<IActionResult> Update(int id,CreateTimetableRequest r)
    {
        var e=await db.TimetableEntries.FindAsync(id);if(e is null)return NotFound();if(r.EndTime<=r.StartTime)return BadRequest(new {message="EndTime must be later than StartTime."});
        if(!await db.Courses.AnyAsync(c=>c.Id==r.CourseId))return BadRequest(new {message="CourseId does not exist."});
        if(await db.TimetableEntries.AnyAsync(t=>t.Id!=id&&t.DayOfWeek==r.DayOfWeek&&t.Room==r.Room&&r.StartTime<t.EndTime&&r.EndTime>t.StartTime))return Conflict(new {message="This room already has a class in that time slot."});
        e.CourseId=r.CourseId;e.DayOfWeek=r.DayOfWeek;e.StartTime=r.StartTime;e.EndTime=r.EndTime;e.Room=r.Room.Trim();e.InstructorOverride=r.InstructorOverride?.Trim();await db.SaveChangesAsync();return Ok(e);
    }
    [HttpDelete("{id:int}"), Authorize(Roles="Admin")]
    public async Task<IActionResult> Delete(int id){var e=await db.TimetableEntries.FindAsync(id);if(e is null)return NotFound();db.TimetableEntries.Remove(e);await db.SaveChangesAsync();return NoContent();}
}
