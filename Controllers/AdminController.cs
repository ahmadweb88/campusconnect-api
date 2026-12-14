using CampusConnect.API.Data;
using CampusConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.API.Controllers;

[ApiController, Route("api/admin"), Authorize(Roles="Admin")]
public class AdminController(AppDbContext db) : ControllerBase
{
    [HttpGet("users")]
    public async Task<IActionResult> Users() => Ok(await db.Users.AsNoTracking().OrderBy(u=>u.Id).Select(u=>new {u.Id,u.FullName,u.Email,u.StudentId,u.Program,u.Semester,u.Role,u.CreatedAt}).ToListAsync());

    [HttpPut("users/{id:int}/role")]
    public async Task<IActionResult> SetRole(int id, SetUserRoleRequest request)
    {
        var role=request.Role.Trim();if(role is not ("Student" or "Admin"))return BadRequest(new {message="Role must be Student or Admin."});
        var user=await db.Users.FindAsync(id);if(user is null)return NotFound();
        if(user.Role=="Admin" && role!="Admin" && await db.Users.CountAsync(u=>u.Role=="Admin")<=1) return BadRequest(new {message="At least one administrator must remain."});
        user.Role=role;await db.SaveChangesAsync();return Ok(new {user.Id,user.Email,user.Role});
    }

    [HttpDelete("users/{id:int}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var user=await db.Users.FindAsync(id);if(user is null)return NotFound();
        if(string.Equals(user.Role,"Admin",StringComparison.OrdinalIgnoreCase))return BadRequest(new {message="Demote the administrator before deleting the account."});
        // Clean up individual timetable overrides (legacy SQLite schema has no FK on the additive column).
        var overrides = await db.TimetableEntries.Where(t => t.UserId == id).ToListAsync();
        db.TimetableEntries.RemoveRange(overrides);
        db.Users.Remove(user);await db.SaveChangesAsync();return NoContent();
    }
}
