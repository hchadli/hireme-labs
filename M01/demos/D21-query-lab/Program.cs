// Demo D21: six experiments on the same 500 missions (100 of them open).
// Every SQL command EF Core sends is counted, so you see what really leaves your code.
// Experiments 5 and 6 tell the same story twice: with optimistic concurrency (a version number), and without.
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

// ── On the slide: the two cures. Both send one query. ──
Title("4. The same list in one query: two ways");

AnsiConsole.MarkupLine("   [bold]a. Include:[/] your PC ──[green]1 query[/]──► the missions [yellow]and all their proposals[/]");
await using (var db = Db.Create())
{
    Db.Counter.Reset();
    var clock = Stopwatch.StartNew();
    var missions = await db.Missions
        .Include(m => m.Proposals)
        .ToListAsync(ct);
    var items = missions.Select(m => new MissionListItem(m.Id, m.TitleEn, m.Proposals.Count)).ToList();
    AnsiConsole.MarkupLine($"   items: {items.Count} | proposals counted: {items.Sum(i => i.ProposalCount)} | {clock.ElapsedMilliseconds} ms");
    AnsiConsole.MarkupLine($"   [bold green]commands executed: {Db.Counter.Executed} (failed: {Db.Counter.Failed})[/]");
    AnsiConsole.MarkupLine($"   proposals loaded into your PC: [bold yellow]{db.ChangeTracker.Entries<Proposal>().Count()}[/]");
}

AnsiConsole.MarkupLine("   [bold]b. Select:[/]  your PC ──[green]1 query[/]──► the list with its counts, [green]nothing more[/]");
await using (var db = Db.Create())
{
    Db.Counter.Reset();
    var clock = Stopwatch.StartNew();
    var items = await db.Missions
        .Select(m => new MissionListItem(m.Id, m.TitleEn, m.Proposals.Count))
        .ToListAsync(ct);
    AnsiConsole.MarkupLine($"   items: {items.Count} | proposals counted: {items.Sum(i => i.ProposalCount)} | {clock.ElapsedMilliseconds} ms");
    AnsiConsole.MarkupLine($"   [bold green]commands executed: {Db.Counter.Executed} (failed: {Db.Counter.Failed})[/]");
    AnsiConsole.MarkupLine($"   proposals loaded into your PC: [bold green]{db.ChangeTracker.Entries<Proposal>().Count()}[/]");
    foreach (var line in Db.Counter.LastSql.Split('\n'))
        AnsiConsole.MarkupLine("   [grey]" + Markup.Escape(line.TrimEnd()) + "[/]");
    Bars("SQL commands sent", ("in a loop  ", slowCommands, Color.Red), ("Include    ", 1, Color.Green), ("Select     ", Db.Counter.Executed, Color.Green));
}
Verdict("Both cure N+1. Need the objects: Include. Need a number: Select.");

// ── On the slide: two people change the same mission ──
Title("5. Optimistic concurrency: two people, one mission, a version number");
AnsiConsole.MarkupLine("   [bold]Optimistic concurrency:[/] nobody is blocked while reading or editing.");
AnsiConsole.MarkupLine("   The check happens only when saving: \"is it still the version I read?\"");
await using (var forClientDb = Db.Create())
await using (var forFreelancerDb = Db.Create())
{
    var id = await forClientDb.Missions.Where(m => m.Status == MissionStatus.Open).Select(m => m.Id).FirstAsync(ct);

    var clientCopy = await forClientDb.Missions.SingleAsync(m => m.Id == id, ct);              // 1. the client opens
    var freelancerCopy = await forFreelancerDb.Missions.SingleAsync(m => m.Id == id, ct);      // 2. the freelancer opens
    var versionBoth = Version(clientCopy.RowVersion);

    clientCopy.Status = MissionStatus.Cancelled;                                               // 3. the client cancels
    await forClientDb.SaveChangesAsync(ct);
    var versionAfter = Version(clientCopy.RowVersion);

    freelancerCopy.Status = MissionStatus.InProgress;                                          // 4. the freelancer starts
    DbUpdateConcurrencyException? refusal = null;
    try { await forFreelancerDb.SaveChangesAsync(ct); }
    catch (DbUpdateConcurrencyException ex) { refusal = ex; }

    var story = new Table().Border(TableBorder.Rounded)
        .AddColumn("[bold]Who[/]").AddColumn("[bold]Does[/]").AddColumn("[bold]Version in the database[/]");
    story.AddRow("client", "1. opens the mission", versionBoth);
    story.AddRow("freelancer", "2. opens the mission", versionBoth);
    story.AddRow("client", $"3. cancels, saves \"if {versionBoth}\"", $"[green]ok[/], becomes [bold]{versionAfter}[/]");
    story.AddRow("freelancer", $"4. starts, saves \"if {versionBoth}\"",
        refusal is null ? "[red]saved?![/]" : $"[bold red]refused[/]: it is {versionAfter} now");
    AnsiConsole.Write(new Padder(story, new Padding(3, 0, 0, 0)));

    if (refusal is not null)
    {
        AnsiConsole.MarkupLine("   [bold red]" + Markup.Escape(refusal.GetType().FullName!) + "[/]");
        // The message, without its last sentence (a link to the documentation), on short lines.
        foreach (var line in Wrap(refusal.Message.Split(" See ")[0], 72))
            AnsiConsole.MarkupLine("   [grey]" + Markup.Escape(line) + "[/]");
    }

    await using var check = Db.Create();
    var status = await check.Missions.Where(m => m.Id == id).Select(m => m.Status).SingleAsync(ct);
    AnsiConsole.MarkupLine($"   status in the database: [bold green]{status}[/]   the cancellation is kept");
}
Verdict("Optimistic concurrency: the second save loses, loudly, and must reload.");

// ── The same four steps on a table that has no version column ──
Title("6. No concurrency check: the same story WITHOUT a version number");
await using (var forClientDb = Db.Create())
await using (var forFreelancerDb = Db.Create())
{
    var clientCopy = await forClientDb.MissionsWithoutVersion.SingleAsync(ct);                 // 1. the client opens
    var freelancerCopy = await forFreelancerDb.MissionsWithoutVersion.SingleAsync(ct);         // 2. the freelancer opens

    clientCopy.Status = MissionStatus.Cancelled;                                               // 3. the client cancels
    await forClientDb.SaveChangesAsync(ct);

    freelancerCopy.Status = MissionStatus.InProgress;                                          // 4. the freelancer starts
    await forFreelancerDb.SaveChangesAsync(ct);                                                // no error at all

    var story = new Table().Border(TableBorder.Rounded)
        .AddColumn("[bold]Who[/]").AddColumn("[bold]Does[/]").AddColumn("[bold]Status in the database[/]");
    story.AddRow("client", "1. opens the mission", "Open");
    story.AddRow("freelancer", "2. opens the mission", "Open");
    story.AddRow("client", "3. cancels, saves", "[green]Cancelled[/]");
    story.AddRow("freelancer", "4. starts, saves", "[bold red]InProgress[/], no error");
    AnsiConsole.Write(new Padder(story, new Padding(3, 0, 0, 0)));

    await using var check = Db.Create();
    var status = await check.MissionsWithoutVersion.Select(m => m.Status).SingleAsync(ct);
    AnsiConsole.MarkupLine($"   status in the database: [bold red]{status}[/]   the cancellation is erased, silently");
}
Verdict("Last write wins, in silence. One line, IsRowVersion(), prevents it.");

// The version of a row, shortened to its last four characters so it can be read aloud.
static string Version(byte[] rowVersion) => Convert.ToHexString(rowVersion)[^4..];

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
    db.MissionsWithoutVersion.Add(new MissionWithoutVersion { TitleEn = "Mission 12", Status = MissionStatus.Open });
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

/// <summary>The same idea as Mission, without the RowVersion column: nothing protects it.</summary>
public class MissionWithoutVersion
{
    public int Id { get; set; }
    public string TitleEn { get; set; } = "";
    public MissionStatus Status { get; set; }
}

public record MissionListItem(int Id, string TitleEn, int ProposalCount);

public class HireMeDbContext(DbContextOptions<HireMeDbContext> options) : DbContext(options)
{
    public DbSet<Mission> Missions => Set<Mission>();
    public DbSet<Proposal> Proposals => Set<Proposal>();
    public DbSet<MissionWithoutVersion> MissionsWithoutVersion => Set<MissionWithoutVersion>();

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
        modelBuilder.Entity<MissionWithoutVersion>(builder =>
        {
            builder.Property(m => m.TitleEn).HasMaxLength(200);
            builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(20);
        });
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
