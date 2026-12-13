// P17 - Unit of Work: several changes saved together, or not at all.
// Run: dotnet run
// The database is SQLite, in memory: nothing to install, and it is created again at each run.

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

// Accepting a proposal means TWO changes:
//   1. the mission becomes "InProgress"
//   2. a payment is reserved for the price of the proposal
// The database refuses a payment of 0 or less (a CHECK constraint).

Title("Accepting a proposal means two changes");
AnsiConsole.MarkupLine("   change 1: the mission becomes [bold]InProgress[/]");
AnsiConsole.MarkupLine("   change 2: a payment is reserved   [grey](the database refuses a payment of 0 or less)[/]");

Title("1. WITHOUT a unit of work: one save per change, and the second one fails");
AnsiConsole.MarkupLine("   change 1 ──[green]save[/]──► database      change 2 ──[red]save refused[/]──► database");
using (var database = new TestDatabase())
{
    using (var db = database.Open())
    {
        var mission = db.Missions.Single();
        try
        {
            mission.Status = "InProgress";
            db.SaveChanges();                                     // change 1 is saved now
            AnsiConsole.MarkupLine("   [green]change 1 saved: the mission is InProgress[/]");

            db.Payments.Add(new Payment { MissionId = mission.Id, Amount = 0m });
            db.SaveChanges();                                     // change 2 is refused
        }
        catch (DbUpdateException)
        {
            AnsiConsole.MarkupLine("   [red]change 2 refused by the database: a payment must be positive[/]");
        }
    }
    database.Show("   <- half of the work was saved", "red");
}

Title("2. WITH a unit of work: both changes, then ONE save");
AnsiConsole.MarkupLine("   change 1 + change 2 ──[red]one save, refused[/]──► database: [green]nothing changes[/]");
using (var database = new TestDatabase())
{
    using (var db = database.Open())
    {
        var mission = db.Missions.Single();
        try
        {
            mission.Status = "InProgress";                                          // change 1, not saved yet
            db.Payments.Add(new Payment { MissionId = mission.Id, Amount = 0m });   // change 2, not saved yet
            db.SaveChanges();                                                       // both, or neither
        }
        catch (DbUpdateException)
        {
            AnsiConsole.MarkupLine("   [yellow]the save is refused: a payment must be positive[/]");
        }
    }
    database.Show("   <- nothing was saved: the mission is untouched", "green");
}

Title("3. WITH a unit of work, and a correct payment");
AnsiConsole.MarkupLine("   change 1 + change 2 ──[green]one save[/]──► database: [green]both are stored[/]");
using (var database = new TestDatabase())
{
    using (var db = database.Open())
    {
        var mission = db.Missions.Single();
        mission.Status = "InProgress";
        db.Payments.Add(new Payment { MissionId = mission.Id, Amount = 900m });
        db.SaveChanges();
        AnsiConsole.MarkupLine("   [green]one save, two changes[/]");
    }
    database.Show("   <- both were saved together", "green");
}

Title("The three stories, side by side");
var stories = new Table().Border(TableBorder.Rounded)
    .AddColumn("").AddColumn("Mission in the database").AddColumn("Payments").AddColumn("Verdict")
    .AddRow("1. one save per change", "[red]InProgress[/]", "[red]0[/]", "[red]half done: started, but no payment[/]")
    .AddRow("2. one save, refused", "[green]Open[/]", "[green]0[/]", "[green]all or nothing: nothing[/]")
    .AddRow("3. one save, accepted", "[green]InProgress[/]", "[green]1[/]", "[green]all or nothing: all[/]");
AnsiConsole.Write(new Padder(stories, new Padding(3, 0, 0, 0)));

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

public class Mission
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Status { get; set; } = "Open";
}

public class Payment
{
    public int Id { get; set; }
    public int MissionId { get; set; }
    public decimal Amount { get; set; }
}

// The DbContext IS the unit of work: it remembers every change, and SaveChanges sends them all in one transaction.
public class HireMeDb(DbContextOptions<HireMeDb> options) : DbContext(options)
{
    public DbSet<Mission> Missions => Set<Mission>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder model) =>
        // SQLite keeps a decimal as text, hence the CAST: the rule is "the amount is more than 0".
        model.Entity<Payment>().ToTable(table => table.HasCheckConstraint("CK_Payment_Amount", "CAST(Amount AS REAL) > 0"));
}

// A fresh database with one open mission, for each of the three blocks.
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");

    public TestDatabase()
    {
        connection.Open();
        using var db = Open();
        db.Database.EnsureCreated();
        db.Missions.Add(new Mission { Title = "Booking website" });
        db.SaveChanges();
    }

    public HireMeDb Open() => new(new DbContextOptionsBuilder<HireMeDb>().UseSqlite(connection).Options);

    // Reads the database again with a new DbContext: what is REALLY stored.
    public void Show(string comment, string color)
    {
        using var db = Open();
        AnsiConsole.MarkupLine($"   [bold {color}]in the database: mission {db.Missions.Single().Status}, payments {db.Payments.Count()}[/]{comment}");
    }

    public void Dispose() => connection.Dispose();
}
