using CampusConnect.API.Data;
using CampusConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.API.Controllers;

[ApiController, Route("api/admin"), Authorize(Roles = "Admin")]
public class AdminAcademicController(AppDbContext db) : ControllerBase
{
    [HttpGet("sections")]
    public async Task<IActionResult> Sections() => Ok(await db.Sections.AsNoTracking()
        .OrderBy(s => s.Program).ThenBy(s => s.Semester).ThenBy(s => s.Name)
        .Select(s => new { s.Id, s.Program, s.Semester, s.Name, StudentCount = s.Students.Count })
        .ToListAsync());

    [HttpPost("sections")]
    public async Task<IActionResult> CreateSection(CreateSectionRequest r)
    {
        var program = r.Program.Trim(); var semester = r.Semester.Trim(); var name = r.Name.Trim();
        if (await db.Sections.AnyAsync(s => s.Program == program && s.Semester == semester && s.Name == name))
            return Conflict(new { message = "This section already exists." });
        var section = new Section { Program = program, Semester = semester, Name = name };
        db.Sections.Add(section); await db.SaveChangesAsync(); return Created($"/api/admin/sections/{section.Id}", section);
    }

    [HttpPut("sections/{id:int}")]
    public async Task<IActionResult> UpdateSection(int id, CreateSectionRequest r)
    {
        var section = await db.Sections.FindAsync(id); if (section is null) return NotFound();
        var program = r.Program.Trim(); var semester = r.Semester.Trim(); var name = r.Name.Trim();
        if (await db.Sections.AnyAsync(s => s.Id != id && s.Program == program && s.Semester == semester && s.Name == name))
            return Conflict(new { message = "This section already exists." });
        section.Program = program; section.Semester = semester; section.Name = name;
        await db.SaveChangesAsync(); return Ok(section);
    }

    [HttpDelete("sections/{id:int}")]
    public async Task<IActionResult> DeleteSection(int id)
    {
        var section = await db.Sections.FindAsync(id); if (section is null) return NotFound();
        // Explicitly clear references because the legacy SQLite schema is upgraded additively.
        await db.Users.Where(u => u.SectionId == id).ExecuteUpdateAsync(setters => setters.SetProperty(u => u.SectionId, (int?)null));
        var entries = await db.TimetableEntries.Where(t => t.SectionId == id).ToListAsync();
        db.TimetableEntries.RemoveRange(entries);
        db.Sections.Remove(section); await db.SaveChangesAsync(); return NoContent();
    }

    [HttpGet("users/{userId:int}/courses")]
    public async Task<IActionResult> StudentCourses(int userId)
    {
        if (!await db.Users.AnyAsync(u => u.Id == userId)) return NotFound(new { message = "Student not found." });
        return Ok(await db.CourseEnrollments.AsNoTracking().Where(e => e.UserId == userId)
            .OrderBy(e => e.Course.Code).Select(e => new { e.CourseId, e.Course.Code, e.Course.Title, e.EnrolledAt }).ToListAsync());
    }

    [HttpPut("users/{userId:int}/courses")]
    public async Task<IActionResult> SetStudentCourses(int userId, AssignCoursesRequest request)
    {
        if (!await db.Users.AnyAsync(u => u.Id == userId && u.Role == "Student"))
            return NotFound(new { message = "Student account not found." });
        var ids = request.CourseIds.Distinct().ToList();
        if (ids.Count != 0 && await db.Courses.CountAsync(c => ids.Contains(c.Id) && c.IsActive) != ids.Count)
            return BadRequest(new { message = "One or more selected courses do not exist or are inactive." });
        var current = await db.CourseEnrollments.Where(e => e.UserId == userId).ToListAsync();
        var remove = current.Where(e => !ids.Contains(e.CourseId)).ToList();
        db.CourseEnrollments.RemoveRange(remove);
        var existingIds = current.Select(e => e.CourseId).ToHashSet();
        foreach (var courseId in ids.Where(id => !existingIds.Contains(id)))
            db.CourseEnrollments.Add(new CourseEnrollment { UserId = userId, CourseId = courseId });
        await db.SaveChangesAsync();
        return Ok(new { message = "Student course assignments saved.", assignedCourseIds = ids });
    }

    [HttpPut("users/{userId:int}/section")]
    public async Task<IActionResult> SetStudentSection(int userId, AssignSectionRequest request)
    {
        var student = await db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.Role == "Student");
        if (student is null) return NotFound(new { message = "Student account not found." });
        if (request.SectionId.HasValue && !await db.Sections.AnyAsync(s => s.Id == request.SectionId.Value))
            return BadRequest(new { message = "Section not found." });
        student.SectionId = request.SectionId; await db.SaveChangesAsync();
        return Ok(new { message = "Student section updated.", student.Id, student.SectionId });
    }

    [HttpGet("users/{userId:int}/academic")]
    public async Task<IActionResult> StudentAcademic(int userId)
    {
        var student = await db.Users.AsNoTracking().Where(u => u.Id == userId)
            .Select(u => new { u.Id, u.FullName, u.Email, u.StudentId, u.Program, u.Semester, u.SectionId,
                Section = u.Section == null ? null : u.Section.Program + " · Semester " + u.Section.Semester + " · " + u.Section.Name })
            .FirstOrDefaultAsync();
        return student is null ? NotFound() : Ok(student);
    }
}
