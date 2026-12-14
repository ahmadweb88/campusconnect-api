using System.Security.Claims;
using CampusConnect.API.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.API.Controllers;

[ApiController, Route("api/timetable"), Authorize]
public class StudentTimetableController(AppDbContext db) : ControllerBase
{
    [HttpGet("mine")]
    public async Task<IActionResult> Mine([FromQuery] int? dayOfWeek = null)
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!int.TryParse(rawId, out var userId)) return Unauthorized();
        var sectionId = await db.Users.Where(u => u.Id == userId).Select(u => u.SectionId).FirstOrDefaultAsync();
        var query = db.TimetableEntries.AsNoTracking().Where(t => t.Course.IsActive &&
            (t.UserId == userId || (sectionId != null && t.SectionId == sectionId) ||
             (t.UserId == null && t.SectionId == null)));
        if (dayOfWeek.HasValue) query = query.Where(t => t.DayOfWeek == dayOfWeek.Value);
        var rows = await query.OrderBy(t => t.DayOfWeek).ThenBy(t => t.StartTime)
            .Select(t => new { t.Id, t.CourseId, CourseCode = t.Course.Code, CourseTitle = t.Course.Title,
                t.DayOfWeek, t.StartTime, t.EndTime, t.Room,
                Instructor = t.InstructorOverride ?? t.Course.Instructor,
                Target = t.UserId == userId ? "Individual" : t.SectionId != null ? "Section" : "General" })
            .ToListAsync();
        // An individual entry for the same course/day replaces that student's section/global entry.
        var overrides = rows.Where(r => r.Target == "Individual").Select(r => (r.CourseId, r.DayOfWeek)).ToHashSet();
        rows = rows.Where(r => r.Target == "Individual" || !overrides.Contains((r.CourseId, r.DayOfWeek))).ToList();
        return Ok(rows);
    }
}
