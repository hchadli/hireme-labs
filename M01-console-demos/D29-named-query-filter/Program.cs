// Demo D29: a mission is never erased, only marked as deleted.
// One line in the model hides deleted missions from EVERY query, even one that forgets the WHERE.
// The filter has a name, so one screen (the administrator's) can switch off that filter and no other.
// It needs LocalDB (installed with Visual Studio). It uses its own database, HireMe_D29.
using Microsoft.EntityFrameworkCore;

var ct = CancellationToken.None;
await Seed();

Console.WriteLine("1. The list page asks for all missions. Nobody wrote a WHERE:");
await using (var db = Db.Create())
{
    var query = db.Missions;
    var missions = await query.ToListAsync(ct);
    Console.WriteLine($"   missions returned: {missions.Count}");
    Console.WriteLine("   " + OneLine(query.ToQueryString()));
}

Console.WriteLine("2. A new query, written later by someone who forgot about deleted missions:");
await using (var db = Db.Create())
{
    var query = db.Missions.Where(m => m.Budget > 1000);
    var missions = await query.ToListAsync(ct);
    Console.WriteLine($"   missions over 1000 returned: {missions.Count} ({string.Join(", ", missions.Select(m => m.TitleEn))})");
    Console.WriteLine("   " + OneLine(query.ToQueryString()));
}

Console.WriteLine("3. The administrator's page switches this one filter off, by its name:");
await using (var db = Db.Create())
{
    // ── On the slide ──
    var query = db.Missions.IgnoreQueryFilters(["NotDeleted"]);
    var missions = await query.ToListAsync(ct);
    Console.WriteLine($"   missions returned: {missions.Count}, of which deleted: {missions.Count(m => m.IsDeleted)}");
    Console.WriteLine("   " + OneLine(query.ToQueryString()));
}

async Task Seed()
{
    await using var db = Db.Create();
    await db.Database.EnsureDeletedAsync(ct);
    await db.Database.EnsureCreatedAsync(ct);
    db.Missions.AddRange(
        new Mission { TitleEn = "Logo redesign", Budget = 1200m },
        new Mission { TitleEn = "Booking website", Budget = 4500m },
        new Mission { TitleEn = "Newsletter template", Budget = 600m },
        new Mission { TitleEn = "Old CRM migration", Budget = 9000m, IsDeleted = true },
        new Mission { TitleEn = "Test mission", Budget = 50m, IsDeleted = true });
    await db.SaveChangesAsync(ct);
    Console.WriteLine("0. database HireMe_D29 created: 5 missions, 2 of them marked as deleted");
}

static string OneLine(string sql) => string.Join(" ", sql.Split('\n').Select(l => l.Trim()));

public class Mission
{
    public int Id { get; set; }
    public string TitleEn { get; set; } = "";
    public decimal Budget { get; set; }
    public bool IsDeleted { get; set; }
}

public class HireMeDbContext(DbContextOptions<HireMeDbContext> options) : DbContext(options)
{
    public DbSet<Mission> Missions => Set<Mission>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Mission>(builder =>
        {
            builder.Property(m => m.TitleEn).HasMaxLength(200);
            builder.Property(m => m.Budget).HasColumnType("decimal(18,2)");

            // ── On the slide: written once, applied to every query on Mission ──
            builder.HasQueryFilter("NotDeleted", m => !m.IsDeleted);
        });
    }
}

public static class Db
{
    public const string ConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=HireMe_D29;Trusted_Connection=True;TrustServerCertificate=True";

    public static HireMeDbContext Create() => new(new DbContextOptionsBuilder<HireMeDbContext>()
        .UseSqlServer(ConnectionString)
        .Options);
}
