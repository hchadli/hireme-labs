// Demo D21: four experiments on the same 500 missions (100 of them open).
// Every SQL command EF Core sends is counted, so you see what really leaves your code.
// It needs LocalDB (installed with Visual Studio). It uses its own database, HireMe_D21.
using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

var ct = CancellationToken.None;
await Seed();

// ── On the slide: IQueryable or IEnumerable ──
Console.WriteLine("1. IQueryable<Mission>: the filter becomes SQL");
await using (var db = Db.Create())
{
    IQueryable<Mission> missions = db.Missions;      // the filter becomes SQL
    var open = await missions.Where(m => m.Status == MissionStatus.Open).ToListAsync(ct);
    Console.WriteLine($"   open missions: {open.Count} | rows that left the database: {db.ChangeTracker.Entries<Mission>().Count()}");
    Console.WriteLine("   " + OneLine(Db.Counter.LastSql));
}

Console.WriteLine("2. IEnumerable<Mission>: the filter runs in C#");
await using (var db = Db.Create())
{
    IEnumerable<Mission> missions = db.Missions;     // the filter runs in C#
    var open = missions.Where(m => m.Status == MissionStatus.Open).ToList();
    Console.WriteLine($"   open missions: {open.Count} | rows that left the database: {db.ChangeTracker.Entries<Mission>().Count()}");
    Console.WriteLine("   " + OneLine(Db.Counter.LastSql));
}

// ── On the slide: the N+1 trap ──
Console.WriteLine("3. N+1: one query for the list, then one more for each mission");
await using (var db = Db.Create())
{
    Db.Counter.Reset();
    var clock = Stopwatch.StartNew();
    var missions = await db.Missions.ToListAsync(ct);
    var items = new List<MissionListItem>();
    foreach (var m in missions)
    {
        var count = await db.Proposals.CountAsync(p => p.MissionId == m.Id, ct);
        items.Add(new MissionListItem(m.Id, m.TitleEn, count));
    }
    Console.WriteLine($"   items: {items.Count} | proposals counted: {items.Sum(i => i.ProposalCount)} | {clock.ElapsedMilliseconds} ms");
    Console.WriteLine($"   commands executed: {Db.Counter.Executed} (failed: {Db.Counter.Failed})");
}

// ── On the slide: one SELECT, only the columns the page shows ──
Console.WriteLine("4. Projection: the same list in one query");
await using (var db = Db.Create())
{
    Db.Counter.Reset();
    var clock = Stopwatch.StartNew();
    var items = await db.Missions
        .Select(m => new MissionListItem(m.Id, m.TitleEn, m.Proposals.Count))
        .ToListAsync(ct);
    Console.WriteLine($"   items: {items.Count} | proposals counted: {items.Sum(i => i.ProposalCount)} | {clock.ElapsedMilliseconds} ms");
    Console.WriteLine($"   commands executed: {Db.Counter.Executed} (failed: {Db.Counter.Failed})");
    foreach (var line in Db.Counter.LastSql.Split('\n'))
        Console.WriteLine("   " + line.TrimEnd());
}

// ── On the slide: two people change the same mission ──
Console.WriteLine("5. Two DbContexts load the same mission; the client cancels, then the contract is signed");
await using (var dbA = Db.Create())
await using (var dbB = Db.Create())
{
    var id = await dbA.Missions.Where(m => m.Status == MissionStatus.Open).Select(m => m.Id).FirstAsync(ct);
    var forClient = await dbA.Missions.SingleAsync(m => m.Id == id, ct);
    var forFreelancer = await dbB.Missions.SingleAsync(m => m.Id == id, ct);

    forClient.Status = MissionStatus.Cancelled;
    await dbA.SaveChangesAsync(ct);
    Console.WriteLine("   first save (Cancelled): ok");

    forFreelancer.Status = MissionStatus.InProgress;
    try
    {
        await dbB.SaveChangesAsync(ct);
        Console.WriteLine("   second save (InProgress): ok");
    }
    catch (DbUpdateConcurrencyException ex)
    {
        Console.WriteLine("   second save (InProgress): " + ex.GetType().FullName);
        Console.WriteLine("   " + ex.Message);
    }

    await using var check = Db.Create();
    var status = await check.Missions.Where(m => m.Id == id).Select(m => m.Status).SingleAsync(ct);
    Console.WriteLine($"   status in the database: {status}");
}

// ── On the slide, last line: SaveChanges saves everything, or nothing ──
Console.WriteLine("6. One SaveChanges with a valid change and an invalid one");
await using (var db = Db.Create())
{
    var mission = await db.Missions.Where(m => m.Status == MissionStatus.Open).FirstAsync(ct);
    mission.Status = MissionStatus.InProgress;                               // valid
    db.Proposals.Add(new Proposal { MissionId = 999999, CoverLetter = "No such mission" });   // invalid
    try
    {
        await db.SaveChangesAsync(ct);
    }
    catch (DbUpdateException ex)
    {
        Console.WriteLine("   " + ex.GetType().Name + ": the proposal points at a mission that does not exist");
    }

    await using var check = Db.Create();
    var status = await check.Missions.Where(m => m.Id == mission.Id).Select(m => m.Status).SingleAsync(ct);
    Console.WriteLine($"   status of the mission in the database: {status} (the valid change was not saved either)");
}

async Task Seed()
{
    await using var db = Db.Create();
    await db.Database.EnsureDeletedAsync(ct);
    await db.Database.EnsureCreatedAsync(ct);
    for (var i = 1; i <= 500; i++)
    {
        var mission = new Mission
        {
            TitleEn = $"Mission {i:000}",
            Budget = 1000m + i * 10m,
            Deadline = new DateTime(2026, 12, 1).AddDays(i),
            Status = (MissionStatus)(i % 5)          // one in five is Open
        };
        for (var j = 1; j <= i % 4; j++)
            mission.Proposals.Add(new Proposal { FreelancerId = j, CoverLetter = $"Proposal {j} for mission {i:000}" });
        db.Missions.Add(mission);
    }
    await db.SaveChangesAsync(ct);
    Console.WriteLine("0. database HireMe_D21 created: 500 missions, 100 of them Open");
}

static string OneLine(string sql) => string.Join(" ", sql.Split('\n').Select(l => l.Trim()));

public enum MissionStatus { Draft, Open, InProgress, Completed, Cancelled }

public class Mission
{
    public int Id { get; set; }
    public string TitleEn { get; set; } = "";
    public decimal Budget { get; set; }
    public DateTime Deadline { get; set; }
    public MissionStatus Status { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public List<Proposal> Proposals { get; } = [];
}

public class Proposal
{
    public int Id { get; set; }
    public int MissionId { get; set; }
    public int FreelancerId { get; set; }
    public string CoverLetter { get; set; } = "";
}

public record MissionListItem(int Id, string TitleEn, int ProposalCount);

public class HireMeDbContext(DbContextOptions<HireMeDbContext> options) : DbContext(options)
{
    public DbSet<Mission> Missions => Set<Mission>();
    public DbSet<Proposal> Proposals => Set<Proposal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Mission>(builder =>
        {
            builder.Property(m => m.TitleEn).HasMaxLength(200);
            builder.Property(m => m.Budget).HasColumnType("decimal(18,2)");
            builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(20);
            builder.Property(m => m.RowVersion).IsRowVersion();   // ← on the slide
            builder.HasMany(m => m.Proposals).WithOne().HasForeignKey(p => p.MissionId);
        });
        modelBuilder.Entity<Proposal>().Property(p => p.CoverLetter).HasMaxLength(2000);
    }
}

public static class Db
{
    public const string ConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=HireMe_D21;Trusted_Connection=True;TrustServerCertificate=True";

    public static readonly CommandCounter Counter = new();

    public static HireMeDbContext Create() => new(new DbContextOptionsBuilder<HireMeDbContext>()
        .UseSqlServer(ConnectionString)
        .AddInterceptors(Counter)
        .Options);
}

/// <summary>Counts every SQL command EF Core sends and remembers the text of the last one.</summary>
public sealed class CommandCounter : DbCommandInterceptor
{
    public int Executed { get; private set; }
    public int Failed { get; private set; }
    public string LastSql { get; private set; } = "";

    public void Reset() { Executed = 0; Failed = 0; }

    private void Count(DbCommand command) { Executed++; LastSql = command.CommandText; }

    public override DbDataReader ReaderExecuted(DbCommand command, CommandExecutedEventData eventData, DbDataReader result)
    { Count(command); return result; }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData, DbDataReader result, CancellationToken cancellationToken = default)
    { Count(command); return new(result); }

    public override object? ScalarExecuted(DbCommand command, CommandExecutedEventData eventData, object? result)
    { Count(command); return result; }

    public override ValueTask<object?> ScalarExecutedAsync(DbCommand command, CommandExecutedEventData eventData, object? result, CancellationToken cancellationToken = default)
    { Count(command); return new(result); }

    public override int NonQueryExecuted(DbCommand command, CommandExecutedEventData eventData, int result)
    { Count(command); return result; }

    public override ValueTask<int> NonQueryExecutedAsync(DbCommand command, CommandExecutedEventData eventData, int result, CancellationToken cancellationToken = default)
    { Count(command); return new(result); }

    public override void CommandFailed(DbCommand command, CommandErrorEventData eventData) => Failed++;

    public override Task CommandFailedAsync(DbCommand command, CommandErrorEventData eventData, CancellationToken cancellationToken = default)
    { Failed++; return Task.CompletedTask; }
}
