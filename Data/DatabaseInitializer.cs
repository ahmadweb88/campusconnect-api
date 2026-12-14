using Microsoft.EntityFrameworkCore;

namespace CampusConnect.API.Data;

/// <summary>
/// Creates the PostgreSQL (Neon) schema on first start.
/// EnsureCreated builds every table, index and foreign key from AppDbContext
/// when the database is empty, and does nothing when the tables already exist,
/// so existing data is never touched.
/// </summary>
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
    }
}
