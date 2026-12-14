using Microsoft.EntityFrameworkCore;

namespace CampusConnect.API.Data;

/// <summary>Idempotent SQLite schema upgrade for the Phase 2 database.</summary>
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(AppDbContext db)
    {
        // Preserve an existing Phase 2 Users table and its records.
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER NOT NULL CONSTRAINT PK_Users PRIMARY KEY AUTOINCREMENT,
                FullName TEXT NOT NULL, Email TEXT NOT NULL, PasswordHash TEXT NOT NULL,
                StudentId TEXT NOT NULL, Program TEXT NOT NULL, Semester TEXT NOT NULL,
                CreatedAt TEXT NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS IX_Users_Email ON Users (Email);
            """);

        var hasRole = false;
        var hasProfileImageUrl = false;
        var connection = db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync();
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA table_info('Users');";
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (string.Equals(reader.GetString(1), "Role", StringComparison.OrdinalIgnoreCase)) hasRole = true;
                if (string.Equals(reader.GetString(1), "ProfileImageUrl", StringComparison.OrdinalIgnoreCase)) hasProfileImageUrl = true;
            }
        }
        if (!hasRole)
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE Users ADD COLUMN Role TEXT NOT NULL DEFAULT 'Student';");
        if (!hasProfileImageUrl)
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE Users ADD COLUMN ProfileImageUrl TEXT NULL;");

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS Courses
 
            (
                Id INTEGER NOT NULL CONSTRAINT PK_Courses PRIMARY KEY AUTOINCREMENT,
                Code TEXT NOT NULL, Title TEXT NOT NULL, Instructor TEXT NOT NULL DEFAULT '',
                CreditHours INTEGER NOT NULL DEFAULT 3, Semester TEXT NOT NULL DEFAULT '', IsActive INTEGER NOT NULL DEFAULT 1
            );
            CREATE UNIQUE INDEX IF NOT EXISTS IX_Courses_Code ON Courses (Code);
            CREATE TABLE IF NOT EXISTS CourseEnrollments (
                Id INTEGER NOT NULL CONSTRAINT PK_CourseEnrollments PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL, CourseId INTEGER NOT NULL, EnrolledAt TEXT NOT NULL,
                CONSTRAINT FK_CourseEnrollments_Users_UserId FOREIGN KEY (UserId) REFERENCES Users (Id) ON DELETE CASCADE,
                CONSTRAINT FK_CourseEnrollments_Courses_CourseId FOREIGN KEY (CourseId) REFERENCES Courses (Id) ON DELETE CASCADE
            );
            CREATE UNIQUE INDEX IF NOT EXISTS IX_CourseEnrollments_UserId_CourseId ON CourseEnrollments (UserId, CourseId);
            CREATE TABLE IF NOT EXISTS TimetableEntries (
                Id INTEGER NOT NULL CONSTRAINT PK_TimetableEntries PRIMARY KEY AUTOINCREMENT,
                CourseId INTEGER NOT NULL, DayOfWeek INTEGER NOT NULL, StartTime TEXT NOT NULL, EndTime TEXT NOT NULL,
                Room TEXT NOT NULL DEFAULT '', InstructorOverride TEXT NULL,
                CONSTRAINT FK_TimetableEntries_Courses_CourseId FOREIGN KEY (CourseId) REFERENCES Courses (Id) ON DELETE CASCADE
            );
            CREATE INDEX IF NOT EXISTS IX_TimetableEntries_CourseId ON TimetableEntries (CourseId);
            CREATE TABLE IF NOT EXISTS Announcements (
                Id INTEGER NOT NULL CONSTRAINT PK_Announcements PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL, Body TEXT NOT NULL, Category TEXT NOT NULL DEFAULT 'General',
                IsPublished INTEGER NOT NULL DEFAULT 1, CreatedAt TEXT NOT NULL, ExpiresAt TEXT NULL, CreatedByUserId INTEGER NOT NULL
            );
            CREATE INDEX IF NOT EXISTS IX_Announcements_IsPublished_CreatedAt ON Announcements (IsPublished, CreatedAt);
            CREATE TABLE IF NOT EXISTS CampusEvents (
                Id INTEGER NOT NULL CONSTRAINT PK_CampusEvents PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL, Description TEXT NOT NULL, Location TEXT NOT NULL DEFAULT '',
                StartsAt TEXT NOT NULL, EndsAt TEXT NOT NULL, IsPublished INTEGER NOT NULL DEFAULT 1,
                CreatedAt TEXT NOT NULL, CreatedByUserId INTEGER NOT NULL
            );
            CREATE INDEX IF NOT EXISTS IX_CampusEvents_IsPublished_StartsAt ON CampusEvents (IsPublished, StartsAt);
            """);

        // Additive upgrade: existing timetable rows remain global (both target columns NULL).
        await AddColumnIfMissing(db, "Users", "SectionId", "INTEGER NULL");
        await AddColumnIfMissing(db, "TimetableEntries", "SectionId", "INTEGER NULL");
        await AddColumnIfMissing(db, "TimetableEntries", "UserId", "INTEGER NULL");
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS Sections (
                Id INTEGER NOT NULL CONSTRAINT PK_Sections PRIMARY KEY AUTOINCREMENT,
                Program TEXT NOT NULL, Semester TEXT NOT NULL, Name TEXT NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS IX_Sections_Program_Semester_Name ON Sections (Program, Semester, Name);
            CREATE INDEX IF NOT EXISTS IX_Users_SectionId ON Users (SectionId);
            CREATE INDEX IF NOT EXISTS IX_TimetableEntries_SectionId ON TimetableEntries (SectionId);
            CREATE INDEX IF NOT EXISTS IX_TimetableEntries_UserId ON TimetableEntries (UserId);
            """);
    }

    private static async Task AddColumnIfMissing(AppDbContext db, string table, string column, string definition)
    {
        var connection = db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open) await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info('{table}');";
        await using var reader = await command.ExecuteReaderAsync();
        var exists = false;
        while (await reader.ReadAsync())
            if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase)) exists = true;
        await reader.CloseAsync();
        if (!exists) await db.Database.ExecuteSqlRawAsync($"ALTER TABLE {table} ADD COLUMN {column} {definition};");
    }
}
