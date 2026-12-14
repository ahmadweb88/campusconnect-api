using System.ComponentModel.DataAnnotations;

namespace CampusConnect.API.Models;

public class Course
{
    public int Id { get; set; }
    [Required, MaxLength(20)] public string Code { get; set; } = "";
    [Required, MaxLength(150)] public string Title { get; set; } = "";
    [MaxLength(100)] public string Instructor { get; set; } = "";
    [Range(1, 10)] public int CreditHours { get; set; } = 3;
    [MaxLength(30)] public string Semester { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public ICollection<CourseEnrollment> Enrollments { get; set; } = new List<CourseEnrollment>();
    public ICollection<TimetableEntry> TimetableEntries { get; set; } = new List<TimetableEntry>();
}

public class CourseEnrollment
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
}

public class TimetableEntry
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public int? SectionId { get; set; }
    public Section? Section { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }
    // DayOfWeek: 0=Sunday through 6=Saturday
    [Range(0, 6)] public int DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    [MaxLength(100)] public string Room { get; set; } = "";
    [MaxLength(100)] public string? InstructorOverride { get; set; }
}

public class Announcement
{
    public int Id { get; set; }
    [Required, MaxLength(180)] public string Title { get; set; } = "";
    [Required, MaxLength(8000)] public string Body { get; set; } = "";
    [MaxLength(30)] public string Category { get; set; } = "General";
    public bool IsPublished { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
    public int CreatedByUserId { get; set; }
}

public class CampusEvent
{
    public int Id { get; set; }
    [Required, MaxLength(180)] public string Title { get; set; } = "";
    [Required, MaxLength(4000)] public string Description { get; set; } = "";
    [MaxLength(180)] public string Location { get; set; } = "";
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public bool IsPublished { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedByUserId { get; set; }
}

public class CreateCourseRequest
{
    [Required, MaxLength(20)] public string Code { get; set; } = "";
    [Required, MaxLength(150)] public string Title { get; set; } = "";
    [MaxLength(100)] public string Instructor { get; set; } = "";
    [Range(1, 10)] public int CreditHours { get; set; } = 3;
    [MaxLength(30)] public string Semester { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
public class CreateTimetableRequest
{
    [Range(1, int.MaxValue)] public int CourseId { get; set; }
    [Range(0, 6)] public int DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    [MaxLength(100)] public string Room { get; set; } = "";
    [MaxLength(100)] public string? InstructorOverride { get; set; }
}
public class CreateAnnouncementRequest
{
    [Required, MaxLength(180)] public string Title { get; set; } = "";
    [Required, MaxLength(8000)] public string Body { get; set; } = "";
    [MaxLength(30)] public string Category { get; set; } = "General";
    public bool IsPublished { get; set; } = true;
    public DateTime? ExpiresAt { get; set; }
}
public class CreateCampusEventRequest
{
    [Required, MaxLength(180)] public string Title { get; set; } = "";
    [Required, MaxLength(4000)] public string Description { get; set; } = "";
    [MaxLength(180)] public string Location { get; set; } = "";
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public bool IsPublished { get; set; } = true;
}
public class SetUserRoleRequest { [Required] public string Role { get; set; } = "Student"; }


public class Section
{
    public int Id { get; set; }
    [Required, MaxLength(100)] public string Program { get; set; } = "";
    [Required, MaxLength(30)] public string Semester { get; set; } = "";
    [Required, MaxLength(30)] public string Name { get; set; } = "";
    public ICollection<User> Students { get; set; } = new List<User>();
    public ICollection<TimetableEntry> TimetableEntries { get; set; } = new List<TimetableEntry>();
}

public class CreateSectionRequest
{
    [Required, MaxLength(100)] public string Program { get; set; } = "";
    [Required, MaxLength(30)] public string Semester { get; set; } = "";
    [Required, MaxLength(30)] public string Name { get; set; } = "";
}
public class AssignCoursesRequest { public List<int> CourseIds { get; set; } = new(); }
public class AssignSectionRequest { public int? SectionId { get; set; } }
public class CreateTargetedTimetableRequest : CreateTimetableRequest
{
    public int? SectionId { get; set; }
    public int? UserId { get; set; }
}
