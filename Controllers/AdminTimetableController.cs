using CampusConnect.API.Data;
using CampusConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.API.Controllers;

[ApiController, Route("api/admin/timetable"), Authorize(Roles = "Admin")]
public class AdminTimetableController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int? sectionId = null, [FromQuery] int? userId = null)
    {
        var q = db.TimetableEntries.AsNoTracking().AsQueryable();
        if (sectionId.HasValue) q = q.Where(t => t.SectionId == sectionId);
        if (userId.HasValue) q = q.Where(t => t.UserId == userId);
        return Ok(await q.OrderBy(t => t.DayOfWeek).ThenBy(t => t.StartTime)
            .Select(t => new { t.Id, t.CourseId, CourseCode = t.Course.Code, CourseTitle = t.Course.Title,
                t.SectionId, t.UserId, t.DayOfWeek, t.StartTime, t.EndTime, t.Room,
                Instructor = t.InstructorOverride ?? t.Course.Instructor }).ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateTargetedTimetableRequest r)
    {
        if ((r.SectionId.HasValue ? 1 : 0) + (r.UserId.HasValue ? 1 : 0) != 1)
            return BadRequest(new { message = "Choose exactly one target: a section or an individual student." });
        if (r.EndTime <= r.StartTime) return BadRequest(new { message = "EndTime must be later than StartTime." });
        if (!await db.Courses.AnyAsync(c => c.Id == r.CourseId && c.IsActive)) return BadRequest(new { message = "Active course not found." });
        if (r.SectionId.HasValue && !await db.Sections.AnyAsync(s => s.Id == r.SectionId)) return BadRequest(new { message = "Section not found." });
        if (r.UserId.HasValue && !await db.Users.AnyAsync(u => u.Id == r.UserId && u.Role == "Student")) return BadRequest(new { message = "Student not found." });
        var overlap = await db.TimetableEntries.AnyAsync(t => t.DayOfWeek == r.DayOfWeek && t.Room == r.Room &&
            r.StartTime < t.EndTime && r.EndTime > t.StartTime && !(r.UserId.HasValue && t.CourseId == r.CourseId));
        if (overlap) return Conflict(new { message = "This room already has a class in that time slot." });
        var entry = new TimetableEntry { CourseId = r.CourseId, SectionId = r.SectionId, UserId = r.UserId,
            DayOfWeek = r.DayOfWeek, StartTime = r.StartTime, EndTime = r.EndTime,
            Room = r.Room.Trim(), InstructorOverride = r.InstructorOverride?.Trim() };
        db.TimetableEntries.Add(entry); await db.SaveChangesAsync(); return Created("/api/admin/timetable", entry);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var entry = await db.TimetableEntries.FindAsync(id); if (entry is null) return NotFound();
        db.TimetableEntries.Remove(entry); await db.SaveChangesAsync(); return NoContent();
    }
}
