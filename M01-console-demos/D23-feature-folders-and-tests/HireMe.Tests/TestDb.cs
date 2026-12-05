using HireMe.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace HireMe.Tests;

internal static class TestDb
{
    /// <summary>
    /// A fresh EF Core in-memory database holding the demo rows:
    /// mission 1 already has an accepted proposal, mission 2 has none.
    /// </summary>
    public static HireMeDbContext Seeded()
    {
        var options = new DbContextOptionsBuilder<HireMeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new HireMeDbContext(options);
        DbSeeder.Seed(db);
        db.ChangeTracker.Clear();
        return db;
    }
}
