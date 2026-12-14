using CampusConnect.API.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusConnect.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<User> Users => Set<User>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseEnrollment> CourseEnrollments => Set<CourseEnrollment>();
    public DbSet<TimetableEntry> TimetableEntries => Set<TimetableEntry>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<CampusEvent> CampusEvents => Set<CampusEvent>();
    public DbSet<Section> Sections => Set<Section>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<User>(e => { e.HasKey(x => x.Id); e.HasIndex(x => x.Email).IsUnique(); e.Property(x => x.Email).HasMaxLength(200).IsRequired(); e.Property(x => x.FullName).HasMaxLength(150).IsRequired(); e.Property(x => x.PasswordHash).IsRequired(); e.Property(x => x.StudentId).HasMaxLength(50); e.Property(x => x.Program).HasMaxLength(100); e.Property(x => x.Semester).HasMaxLength(20); e.Property(x => x.Role).HasMaxLength(20).HasDefaultValue("Student"); e.Property(x => x.ProfileImageUrl).HasMaxLength(500); });
        modelBuilder.Entity<Course>(e => { e.HasIndex(x => x.Code).IsUnique(); e.Property(x => x.Code).IsRequired(); e.Property(x => x.Title).IsRequired(); });
        modelBuilder.Entity<CourseEnrollment>(e => { e.HasIndex(x => new { x.UserId, x.CourseId }).IsUnique(); e.HasOne(x => x.User).WithMany(x => x.Enrollments).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade); e.HasOne(x => x.Course).WithMany(x => x.Enrollments).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade); });
        modelBuilder.Entity<User>().HasOne(x => x.Section).WithMany(x => x.Students).HasForeignKey(x => x.SectionId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Section>().HasIndex(x => new { x.Program, x.Semester, x.Name }).IsUnique();
        modelBuilder.Entity<TimetableEntry>().HasOne(x => x.Section).WithMany(x => x.TimetableEntries).HasForeignKey(x => x.SectionId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<TimetableEntry>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<TimetableEntry>().HasOne(x => x.Course).WithMany(x => x.TimetableEntries).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Announcement>().HasIndex(x => new { x.IsPublished, x.CreatedAt });
        modelBuilder.Entity<CampusEvent>().HasIndex(x => new { x.IsPublished, x.StartsAt });
    }
}
