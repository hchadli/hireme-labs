// Demo D31: the same question asked twice, "which missions have a budget over 1000?"
// With EF Core, you write C# and EF Core writes the SQL.
// With Dapper, you write the SQL and Dapper fills your objects with the result.
// Then the speed of reading: EF Core, EF Core told that it only reads (AsNoTracking), and Dapper.
// It needs LocalDB (installed with Visual Studio). It uses its own database, HireMe_D31.
using System.Diagnostics;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

var ct = CancellationToken.None;
await Seed();

Console.WriteLine("1. EF Core: you write C#, EF Core writes the SQL");
await using (var db = Db.Create())
{
    // ── On the slide ──
    var query = db.Missions.Where(m => m.Budget > 1000);
    var missions = await query.ToListAsync(ct);

    Show(missions);
    Console.WriteLine("   SQL written by EF Core: " + string.Join(" ", query.ToQueryString().Split('\n').Select(l => l.Trim())));
}

Console.WriteLine("2. Dapper: you write the SQL, Dapper fills the objects");
await using (var connection = new SqlConnection(Db.ConnectionString))
{
    // ── On the slide ──
    const string sql = "SELECT Id, TitleEn, Budget FROM Missions WHERE Budget > @min";
    var missions = await connection.QueryAsync<Mission>(sql, new { min = 1000 });

    Show(missions.ToList());
    Console.WriteLine("   SQL written by you:     " + sql);
}

// ── 3. Speed. The times change from one PC to another; run it and read your own. ──
const int Reads = 40;
await AddManyMissions(5000);
Console.WriteLine($"3. Speed: 5000 missions are added, then all the missions are read {Reads} times");

var tracked = await TimePerRead(async () =>
{
    await using var db = Db.Create();
    return (await db.Missions.ToListAsync(ct)).Count;
});
var readOnly = await TimePerRead(async () =>
{
    await using var db = Db.Create();
    // ── On the slide: one word tells EF Core that these objects will not be changed ──
    return (await db.Missions.AsNoTracking().ToListAsync(ct)).Count;
});
var dapper = await TimePerRead(async () =>
{
    await using var connection = new SqlConnection(Db.ConnectionString);
    return (await connection.QueryAsync<Mission>("SELECT Id, TitleEn, Budget FROM Missions")).Count();
});

Console.WriteLine(FormattableString.Invariant($"   EF Core                  : {tracked,5:0.0} ms per read   it remembers every object, in case you change it"));
Console.WriteLine(FormattableString.Invariant($"   EF Core + AsNoTracking() : {readOnly,5:0.0} ms per read   read only: nothing to remember"));
Console.WriteLine(FormattableString.Invariant($"   Dapper                   : {dapper,5:0.0} ms per read"));
Console.WriteLine("   Reading for display? Say AsNoTracking(). The rest is a few milliseconds.");

// Runs the same read many times and returns the average time of one read, in milliseconds.
async Task<double> TimePerRead(Func<Task<int>> read)
{
    await read();                                   // warm-up: the first call is always slower
    await read();
    var clock = Stopwatch.StartNew();
    for (var i = 0; i < Reads; i++) await read();
    return clock.Elapsed.TotalMilliseconds / Reads;
}

async Task AddManyMissions(int count)
{
    await using var db = Db.Create();
    db.Missions.AddRange(Enumerable.Range(1, count).Select(i => new Mission { TitleEn = $"Mission {i:0000}", Budget = 100 + i }));
    await db.SaveChangesAsync(ct);
}

static void Show(List<Mission> missions) =>
    Console.WriteLine($"   {missions.Count} missions: {string.Join(", ", missions.OrderBy(m => m.TitleEn).Select(m => $"{m.TitleEn} ({m.Budget:0})"))}");

async Task Seed()
{
    await using var db = Db.Create();
    await db.Database.EnsureDeletedAsync(ct);
    await db.Database.EnsureCreatedAsync(ct);
    db.Missions.AddRange(
        new Mission { TitleEn = "Logo redesign", Budget = 1200m },
        new Mission { TitleEn = "Booking website", Budget = 4500m },
        new Mission { TitleEn = "Newsletter template", Budget = 600m });
    await db.SaveChangesAsync(ct);
    Console.WriteLine("0. database HireMe_D31 created: 3 missions, 2 of them over 1000");
}

public class Mission
{
    public int Id { get; set; }
    public string TitleEn { get; set; } = "";
    public decimal Budget { get; set; }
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
        });
    }
}

public static class Db
{
    public const string ConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=HireMe_D31;Trusted_Connection=True;TrustServerCertificate=True";

    public static HireMeDbContext Create() => new(new DbContextOptionsBuilder<HireMeDbContext>()
        .UseSqlServer(ConnectionString)
        .Options);
}
