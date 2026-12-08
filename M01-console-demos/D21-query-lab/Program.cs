// Demo D21: six experiments on the same 500 missions (100 of them open).
// Every SQL command EF Core sends is counted, so you see what really leaves your code.
// Each experiment has a small drawing, and the numbers that matter are in colour: green is fine, red is the trap.
// It needs LocalDB (installed with Visual Studio). It uses its own database, HireMe_D21.
using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Spectre.Console;

var ct = CancellationToken.None;
await Seed();

// ── On the slide: IQueryable or IEnumerable ──
Title("1. IQueryable<Mission>: the filter becomes SQL");
AnsiConsole.MarkupLine("   database, 500 missions ──[green]WHERE Status = 'Open'[/]──► [green]100 rows[/] ──► your PC");
await using (var db = Db.Create())
{
    IQueryable<Mission> missions = db.Missions;      // the filter becomes SQL
    var open = await missions.Where(m => m.Status == MissionStatus.Open).ToListAsync(ct);
    AnsiConsole.MarkupLine($"   open missions: {open.Count} | rows that left the database: [bold green]{db.ChangeTracker.Entries<Mission>().Count()}[/]");
    Sql(Db.Counter.LastSql);
}

Title("2. IEnumerable<Mission>: the filter runs in C#");
AnsiConsole.MarkupLine("   database, 500 missions ──► [red]500 rows[/] ──► your PC ──[red]filter in C#[/]──► 100 kept");
await using (var db = Db.Create())
{
    IEnumerable<Mission> missions = db.Missions;     // the filter runs in C#
    var open = missions.Where(m => m.Status == MissionStatus.Open).ToList();
    AnsiConsole.MarkupLine($"   open missions: {open.Count} | rows that left the database: [bold red]{db.ChangeTracker.Entries<Mission>().Count()}[/]");
    Sql(Db.Counter.LastSql);
}
Bars("Rows sent to your PC", ("IQueryable ", 100, Color.Green), ("IEnumerable", 500, Color.Red));
Verdict("Same 100 missions on screen. One word decides who does the filtering.");

// ── On the slide: the N+1 trap ──
Title("3. N+1: one query for the list, then one more for each mission");
AnsiConsole.MarkupLine("   your PC ──[red]1 query[/]──► the list, then ──[red]500 queries[/]──► one per mission");
int slowCommands;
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
    slowCommands = Db.Counter.Executed;
    AnsiConsole.MarkupLine($"   items: {items.Count} | proposals counted: {items.Sum(i => i.ProposalCount)} | {clock.ElapsedMilliseconds} ms");
    AnsiConsole.MarkupLine($"   [bold red]commands executed: {Db.Counter.Executed} (failed: {Db.Counter.Failed})[/]");
}

// ── On the slide: one SELECT, only the columns the page shows ──
Title("4. Projection: the same list in one query");
AnsiConsole.MarkupLine("   your PC ──[green]1 query[/]──► the list with its counts, all at once");
await using (var db = Db.Create())
{
    Db.Counter.Reset();
    var clock = Stopwatch.StartNew();
    var items = await db.Missions
        .Select(m => new MissionListItem(m.Id, m.TitleEn, m.Proposals.Count))
        .ToListAsync(ct);
    AnsiConsole.MarkupLine($"   items: {items.Count} | proposals counted: {items.Sum(i => i.ProposalCount)} | {clock.ElapsedMilliseconds} ms");
    AnsiConsole.MarkupLine($"   [bold green]commands executed: {Db.Counter.Executed} (failed: {Db.Counter.Failed})[/]");
    foreach (var line in Db.Counter.LastSql.Split('\n'))
        AnsiConsole.MarkupLine("   [grey]" + Markup.Escape(line.TrimEnd()) + "[/]");
    Bars("SQL commands sent", ("in a loop  ", slowCommands, Color.Red), ("one query  ", Db.Counter.Executed, Color.Green));
}
Verdict("Same list, same numbers. A query written inside a loop is the trap.");

// ── On the slide: two people change the same mission ──
Title("5. Two people load the same mission, then both save");
AnsiConsole.MarkupLine("   [bold]client    [/] loads ──► sets Cancelled ──► [green]saves: ok[/]");
AnsiConsole.MarkupLine("   [bold]freelancer[/] loads ──────────────────────────────► sets InProgress ──► [red]refused[/]");
await using (var dbA = Db.Create())
await using (var dbB = Db.Create())
{
    var id = await dbA.Missions.Where(m => m.Status == MissionStatus.Open).Select(m => m.Id).FirstAsync(ct);
    var forClient = await dbA.Missions.SingleAsync(m => m.Id == id, ct);
    var forFreelancer = await dbB.Missions.SingleAsync(m => m.Id == id, ct);

    forClient.Status = MissionStatus.Cancelled;
    await dbA.SaveChangesAsync(ct);
    AnsiConsole.MarkupLine("   first save (Cancelled): [green]ok[/]");

    forFreelancer.Status = MissionStatus.InProgress;
    try
    {
        await dbB.SaveChangesAsync(ct);
        AnsiConsole.MarkupLine("   second save (InProgress): ok");
    }
    catch (DbUpdateConcurrencyException ex)
    {
        AnsiConsole.MarkupLine("   second save (InProgress): [bold red]refused[/]");
        AnsiConsole.MarkupLine("   [bold red]" + Markup.Escape(ex.GetType().FullName!) + "[/]");
        // The message, without its last sentence (a link to the documentation), on short lines.
        foreach (var line in Wrap(ex.Message.Split(" See ")[0], 72))
            AnsiConsole.MarkupLine("   [grey]" + Markup.Escape(line) + "[/]");
    }

    await using var check = Db.Create();
    var status = await check.Missions.Where(m => m.Id == id).Select(m => m.Status).SingleAsync(ct);
    AnsiConsole.MarkupLine($"   status in the database: [bold]{status}[/]");
}
Verdict("The second save loses, loudly. Nobody overwrites the other in silence.");

// ── On the slide, last line: SaveChanges saves everything, or nothing ──
Title("6. One SaveChanges with a valid change and an invalid one");
AnsiConsole.MarkupLine("   [green]mission ─► InProgress (valid)[/]  +  [red]proposal for a missing mission (invalid)[/]");
AnsiConsole.MarkupLine("   one SaveChanges ──► [red]nothing is saved[/]");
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
        AnsiConsole.MarkupLine("   [bold red]" + ex.GetType().Name + "[/]: the proposal points at a mission that does not exist");
    }

    await using var check = Db.Create();
    var status = await check.Missions.Where(m => m.Id == mission.Id).Select(m => m.Status).SingleAsync(ct);
    AnsiConsole.MarkupLine($"   mission status in the database: [bold]{status}[/] (the valid change was not saved)");
}
Verdict("All or nothing: the database never keeps half of an operation.");

// A coloured title line for each experiment.
static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

// The one sentence to remember, after an experiment.
static void Verdict(string text) => AnsiConsole.MarkupLine("   [bold]=> " + Markup.Escape(text) + "[/]");

// The SQL that really left, shortened to one line: the list of columns is replaced by "...".
static void Sql(string sql)
{
    var oneLine = string.Join(" ", sql.Split('\n').Select(l => l.Trim()));
    var from = oneLine.IndexOf(" FROM ", StringComparison.Ordinal);
    AnsiConsole.MarkupLine("   [grey]SQL: SELECT ..." + Markup.Escape(from < 0 ? oneLine : oneLine[from..]) + "[/]");
}

// Cuts a long sentence into lines of at most `width` characters, at the spaces.
static IEnumerable<string> Wrap(string text, int width)
{
    var line = "";
    foreach (var word in text.Split(' '))
    {
        if (line.Length > 0 && line.Length + 1 + word.Length > width) { yield return line; line = ""; }
        line += (line.Length > 0 ? " " : "") + word;
    }
    if (line.Length > 0) yield return line;
}

// Two bars side by side, so the difference is seen before it is read.
static void Bars(string label, params (string Name, int Value, Color Colour)[] bars)
{
    var chart = new BarChart().Width(60).Label("[bold]" + Markup.Escape(label) + "[/]").LeftAlignLabel();
    foreach (var bar in bars) chart.AddItem(bar.Name, bar.Value, bar.Colour);
    AnsiConsole.Write(new Padder(chart, new Padding(3, 0, 0, 0)));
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
