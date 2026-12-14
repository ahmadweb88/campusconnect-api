using System.Security.Claims;
using CampusConnect.API.Data;
using CampusConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.API.Controllers;

[ApiController, Route("api/courses")]
public class CoursesController(AppDbContext db) : ControllerBase
{
    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> GetAll() => Ok(await db.Courses.AsNoTracking().Where(c=>c.IsActive).OrderBy(c=>c.Code).Select(c=>new {c.Id,c.Code,c.Title,c.Instructor,c.CreditHours,c.Semester,c.IsActive}).ToListAsync());

    [HttpGet("{id:int}"), AllowAnonymous]
    public async Task<IActionResult> Get(int id) { var c=await db.Courses.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==id && x.IsActive); return c is null?NotFound():Ok(c); }

    [HttpPost, Authorize(Roles="Admin")]
    public async Task<IActionResult> Create(CreateCourseRequest r)
    {
        var code=r.Code.Trim().ToUpperInvariant();
        if(await db.Courses.AnyAsync(c=>c.Code==code)) return Conflict(new {message="Course code already exists."});
        var c=new Course {Code=code,Title=r.Title.Trim(),Instructor=r.Instructor.Trim(),CreditHours=r.CreditHours,Semester=r.Semester.Trim(),IsActive=r.IsActive};
        db.Courses.Add(c); await db.SaveChangesAsync(); return CreatedAtAction(nameof(Get),new{id=c.Id},c);
    }
    [HttpPut("{id:int}"), Authorize(Roles="Admin")]
    public async Task<IActionResult> Update(int id, CreateCourseRequest r)
    {
        var c=await db.Courses.FindAsync(id); if(c is null)return NotFound(); var code=r.Code.Trim().ToUpperInvariant();
        if(await db.Courses.AnyAsync(x=>x.Id!=id && x.Code==code))return Conflict(new {message="Course code already exists."});
        c.Code=code;c.Title=r.Title.Trim();c.Instructor=r.Instructor.Trim();c.CreditHours=r.CreditHours;c.Semester=r.Semester.Trim();c.IsActive=r.IsActive;await db.SaveChangesAsync();return Ok(c);
    }
    [HttpDelete("{id:int}"), Authorize(Roles="Admin")]
    public async Task<IActionResult> Delete(int id) { var c=await db.Courses.FindAsync(id);if(c is null)return NotFound();db.Courses.Remove(c);await db.SaveChangesAsync();return NoContent(); }

    [HttpGet("mine"), Authorize]
    public async Task<IActionResult> Mine() { var id=GetUserId();return Ok(await db.CourseEnrollments.AsNoTracking().Where(e=>e.UserId==id).Select(e=>new {e.Course.Id,e.Course.Code,e.Course.Title,e.Course.Instructor,e.Course.CreditHours,e.Course.Semester,e.EnrolledAt}).ToListAsync()); }
    [HttpPost("{id:int}/enroll"), Authorize]
    public async Task<IActionResult> Enroll(int id)
    {
        var userId=GetUserId();if(!await db.Courses.AnyAsync(c=>c.Id==id&&c.IsActive))return NotFound(new {message="Course not found."});
        if(await db.CourseEnrollments.AnyAsync(e=>e.UserId==userId&&e.CourseId==id))return Conflict(new {message="Already enrolled."});
        db.CourseEnrollments.Add(new CourseEnrollment{UserId=userId,CourseId=id});await db.SaveChangesAsync();return Ok(new {message="Enrolled successfully."});
    }
    [HttpDelete("{id:int}/enroll"), Authorize]
    public async Task<IActionResult> Unenroll(int id) { var e=await db.CourseEnrollments.FirstOrDefaultAsync(x=>x.UserId==GetUserId()&&x.CourseId==id);if(e is null)return NotFound();db.CourseEnrollments.Remove(e);await db.SaveChangesAsync();return NoContent(); }
    private int GetUserId()=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub")!);
}
