namespace CampusConnect.API.Models;

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string Program { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;
    public string Role { get; set; } = "Student";
    public string? ProfileImageUrl { get; set; }
    public int? SectionId { get; set; }
    public Section? Section { get; set; }
    public ICollection<CourseEnrollment> Enrollments { get; set; } = new List<CourseEnrollment>();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
