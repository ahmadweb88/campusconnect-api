using System.Security.Claims;
using CampusConnect.API.Data;
using CampusConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.API.Controllers;

[ApiController, Route("api/events")]
public class EventsController(AppDbContext db) : ControllerBase
{
    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> GetAll([FromQuery]bool upcomingOnly=true) { var now=DateTime.UtcNow;var q=db.CampusEvents.AsNoTracking().Where(e=>e.IsPublished);if(upcomingOnly)q=q.Where(e=>e.EndsAt>=now);return Ok(await q.OrderBy(e=>e.StartsAt).Select(e=>new {e.Id,e.Title,e.Description,e.Location,e.StartsAt,e.EndsAt,e.CreatedAt}).ToListAsync()); }
    [HttpGet("{id:int}"), AllowAnonymous]
    public async Task<IActionResult> Get(int id) { var e=await db.CampusEvents.AsNoTracking().Where(e=>e.Id==id&&e.IsPublished).Select(e=>new {e.Id,e.Title,e.Description,e.Location,e.StartsAt,e.EndsAt,e.CreatedAt}).FirstOrDefaultAsync();return e is null?NotFound():Ok(e); }
    [HttpPost, Authorize(Roles="Admin")]
    public async Task<IActionResult> Create(CreateCampusEventRequest r) { if(r.EndsAt<=r.StartsAt)return BadRequest(new {message="EndsAt must be later than StartsAt."});var e=new CampusEvent{Title=r.Title.Trim(),Description=r.Description.Trim(),Location=r.Location.Trim(),StartsAt=r.StartsAt,EndsAt=r.EndsAt,IsPublished=r.IsPublished,CreatedByUserId=CurrentUserId()};db.CampusEvents.Add(e);await db.SaveChangesAsync();return CreatedAtAction(nameof(Get),new{id=e.Id},e); }
    [HttpPut("{id:int}"), Authorize(Roles="Admin")]
    public async Task<IActionResult> Update(int id,CreateCampusEventRequest r) { var e=await db.CampusEvents.FindAsync(id);if(e is null)return NotFound();if(r.EndsAt<=r.StartsAt)return BadRequest(new {message="EndsAt must be later than StartsAt."});e.Title=r.Title.Trim();e.Description=r.Description.Trim();e.Location=r.Location.Trim();e.StartsAt=r.StartsAt;e.EndsAt=r.EndsAt;e.IsPublished=r.IsPublished;await db.SaveChangesAsync();return Ok(e); }
    [HttpDelete("{id:int}"), Authorize(Roles="Admin")]
    public async Task<IActionResult> Delete(int id) { var e=await db.CampusEvents.FindAsync(id);if(e is null)return NotFound();db.CampusEvents.Remove(e);await db.SaveChangesAsync();return NoContent(); }
    private int CurrentUserId()=>int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub")!);
}
