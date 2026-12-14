using System.Security.Claims;
using CampusConnect.API.Data;
using CampusConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.API.Controllers;

[ApiController, Route("api/announcements")]
public class AnnouncementsController(AppDbContext db) : ControllerBase
{
    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> GetAll() { var now=DateTime.UtcNow;return Ok(await db.Announcements.AsNoTracking().Where(a=>a.IsPublished&&(a.ExpiresAt==null||a.ExpiresAt>now)).OrderByDescending(a=>a.CreatedAt).Select(a=>new {a.Id,a.Title,a.Body,a.Category,a.CreatedAt,a.ExpiresAt}).ToListAsync()); }
    [HttpGet("{id:int}"), AllowAnonymous]
    public async Task<IActionResult> Get(int id) { var now=DateTime.UtcNow;var a=await db.Announcements.AsNoTracking().Where(a=>a.Id==id&&a.IsPublished&&(a.ExpiresAt==null||a.ExpiresAt>now)).Select(a=>new {a.Id,a.Title,a.Body,a.Category,a.CreatedAt,a.ExpiresAt}).FirstOrDefaultAsync();return a is null?NotFound():Ok(a); }
    [HttpPost, Authorize(Roles="Admin")]
    public async Task<IActionResult> Create(CreateAnnouncementRequest r) { if(r.ExpiresAt.HasValue&&r.ExpiresAt<=DateTime.UtcNow)return BadRequest(new {message="Expiry must be in the future."});var a=new Announcement{Title=r.Title.Trim(),Body=r.Body.Trim(),Category=r.Category.Trim(),IsPublished=r.IsPublished,ExpiresAt=r.ExpiresAt,CreatedByUserId=CurrentUserId()};db.Announcements.Add(a);await db.SaveChangesAsync();return CreatedAtAction(nameof(Get),new{id=a.Id},a); }
    [HttpPut("{id:int}"), Authorize(Roles="Admin")]
    public async Task<IActionResult> Update(int id,CreateAnnouncementRequest r) { var a=await db.Announcements.FindAsync(id);if(a is null)return NotFound();a.Title=r.Title.Trim();a.Body=r.Body.Trim();a.Category=r.Category.Trim();a.IsPublished=r.IsPublished;a.ExpiresAt=r.ExpiresAt;await db.SaveChangesAsync();return Ok(a); }
    [HttpDelete("{id:int}"), Authorize(Roles="Admin")]
    public async Task<IActionResult> Delete(int id) { var a=await db.Announcements.FindAsync(id);if(a is null)return NotFound();db.Announcements.Remove(a);await db.SaveChangesAsync();return NoContent(); }
    private int CurrentUserId()=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub")!);
}
