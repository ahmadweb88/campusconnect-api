using System.Security.Claims;
using CampusConnect.API.Data;
using CampusConnect.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.API.Controllers;

[ApiController, Route("api/profile"), Authorize]
public class ProfileController(AppDbContext db, IWebHostEnvironment environment) : ControllerBase
{
    private const long MaxImageBytes = 5 * 1024 * 1024;
    private const string ProfileUploadPrefix = "/uploads/profile/";

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);

    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me()
    {
        var u = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == CurrentUserId);
        if (u is null) return NotFound();
        return Ok(new UserDto { Id=u.Id, FullName=u.FullName, Email=u.Email, StudentId=u.StudentId, Program=u.Program, Semester=u.Semester, Role=u.Role, ProfileImageUrl=u.ProfileImageUrl });
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe(UpdateProfileRequest request)
    {
        var u = await db.Users.FirstOrDefaultAsync(x => x.Id == CurrentUserId);
        if (u is null) return NotFound();
        u.FullName = request.FullName.Trim(); u.StudentId = request.StudentId.Trim();
        u.Program = request.Program.Trim(); u.Semester = request.Semester.Trim();
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>
    /// Upload or replace the signed-in user's profile image.
    /// Send multipart/form-data with a file field named "image".
    /// Accepted formats: JPEG, PNG, and WebP. Maximum size: 5 MB.
    /// </summary>
    [HttpPost("me/image")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [ProducesResponseType(typeof(ProfileImageUploadResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProfileImageUploadResponse>> UploadProfileImage(
        IFormFile? image,
        CancellationToken cancellationToken)
    {
        if (image is null || image.Length == 0)
            return BadRequest(new { message = "Please choose an image file." });

        if (image.Length > MaxImageBytes)
            return BadRequest(new { message = "Image must be 5 MB or smaller." });

        var detectedExtension = await DetectImageExtensionAsync(image, cancellationToken);
        if (detectedExtension is null)
            return BadRequest(new { message = "Only valid JPEG, PNG, or WebP images are supported." });

        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == CurrentUserId, cancellationToken);
        if (user is null)
            return NotFound(new { message = "User profile was not found." });

        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var uploadDirectory = Path.Combine(webRoot, "uploads", "profile");
        Directory.CreateDirectory(uploadDirectory);

        var fileName = $"{Guid.NewGuid():N}{detectedExtension}";
        var physicalPath = Path.Combine(uploadDirectory, fileName);
        var relativeUrl = $"{ProfileUploadPrefix}{fileName}";

        try
        {
            await using (var output = new FileStream(
                physicalPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                bufferSize: 81920, useAsync: true))
            {
                await image.CopyToAsync(output, cancellationToken);
            }

            var previousUrl = user.ProfileImageUrl;
            user.ProfileImageUrl = relativeUrl;
            await db.SaveChangesAsync(cancellationToken);

            TryDeletePreviousProfileImage(previousUrl, uploadDirectory, fileName);

            return Ok(new ProfileImageUploadResponse
            {
                ProfileImageUrl = relativeUrl,
                Message = "Profile image uploaded successfully."
            });
        }
        catch
        {
            if (System.IO.File.Exists(physicalPath))
                System.IO.File.Delete(physicalPath);
            throw;
        }
    }

    private static async Task<string?> DetectImageExtensionAsync(
        IFormFile image, CancellationToken cancellationToken)
    {
        var header = new byte[12];
        await using var stream = image.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);

        if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return ".jpg";

        if (read >= 8 &&
            header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E &&
            header[3] == 0x47 && header[4] == 0x0D && header[5] == 0x0A &&
            header[6] == 0x1A && header[7] == 0x0A)
            return ".png";

        if (read >= 12 &&
            header[0] == (byte)'R' && header[1] == (byte)'I' &&
            header[2] == (byte)'F' && header[3] == (byte)'F' &&
            header[8] == (byte)'W' && header[9] == (byte)'E' &&
            header[10] == (byte)'B' && header[11] == (byte)'P')
            return ".webp";

        return null;
    }

    private static void TryDeletePreviousProfileImage(
        string? previousUrl, string uploadDirectory, string newFileName)
    {
        if (string.IsNullOrWhiteSpace(previousUrl) ||
            !previousUrl.StartsWith(ProfileUploadPrefix, StringComparison.Ordinal) ||
            Path.GetFileName(previousUrl) == newFileName)
            return;

        var oldFileName = Path.GetFileName(previousUrl);
        if (string.IsNullOrWhiteSpace(oldFileName))
            return;

        var oldPath = Path.Combine(uploadDirectory, oldFileName);
        try
        {
            if (System.IO.File.Exists(oldPath))
                System.IO.File.Delete(oldPath);
        }
        catch
        {
            // A cleanup failure should not invalidate a successful upload.
        }
    }
}

public class ProfileImageUploadResponse
{
    public string ProfileImageUrl { get; set; } = "";
    public string Message { get; set; } = "";
}

public class UpdateProfileRequest
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(150)] public string FullName { get; set; } = "";
    [System.ComponentModel.DataAnnotations.MaxLength(50)] public string StudentId { get; set; } = "";
    [System.ComponentModel.DataAnnotations.MaxLength(100)] public string Program { get; set; } = "";
    [System.ComponentModel.DataAnnotations.MaxLength(20)] public string Semester { get; set; } = "";
}
