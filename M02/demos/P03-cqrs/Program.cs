// P03 - CQRS: one class per question (query) and one per intention (command).
// Run: dotnet run

using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

var store = new List<Mission>
{
    new(1, "Logo redesign", 1200m),
    new(2, "Booking website", 4500m),
};

Title("BEFORE: one service class, every use case inside");
var service = new MissionService(store);
int methods = typeof(MissionService).GetMethods().Count(m => m.DeclaringType == typeof(MissionService));
AnsiConsole.MarkupLine($"   [red]MissionService has {methods} public methods; each new screen adds one more.[/]");

Title("AFTER: two kinds of classes");
var kinds = new Table().Border(TableBorder.Rounded)
    .AddColumn("").AddColumn("[green]Query[/]").AddColumn("[yellow]Command[/]")
    .AddRow("It is", "a question", "an intention")
    .AddRow("Changes something?", "[green]never[/]", "[yellow]always[/]")
    .AddRow("Returns", "data shaped for a screen", "very little: an id");
AnsiConsole.Write(new Padder(kinds, new Padding(3, 0, 0, 0)));

Title("AFTER, a QUERY: a question. It changes nothing.");
var getMissions = new GetMissionsHandler(store);
IReadOnlyList<MissionSummary> summaries = getMissions.Handle(new GetMissions());
foreach (var summary in summaries) AnsiConsole.MarkupLine($"   [green]{summary.Title} ({summary.Budget})[/]");
AnsiConsole.MarkupLine($"   missions in the store after the query: [bold green]{store.Count}[/]");

Title("AFTER, a COMMAND: an intention. It changes something.");
var createMission = new CreateMissionHandler(store);
int id = createMission.Handle(new CreateMission("Mobile app", 8000m));
AnsiConsole.MarkupLine($"   [yellow]created mission {id}[/]");
AnsiConsole.MarkupLine($"   missions in the store after the command: [bold yellow]{store.Count}[/]");

Title("The command refuses what breaks a rule");
try
{
    createMission.Handle(new CreateMission("Free work", 0m));
}
catch (ArgumentException error)
{
    AnsiConsole.MarkupLine($"   [bold red]refused: {error.Message}[/]");
}

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

public record Mission(int Id, string Title, decimal Budget);

// ---------- BEFORE ----------
public class MissionService(List<Mission> store)
{
    public List<Mission> GetAll() => store;
    public Mission? GetById(int id) => store.FirstOrDefault(m => m.Id == id);
    public List<Mission> Search(string text) => store.Where(m => m.Title.Contains(text)).ToList();
    public int Create(string title, decimal budget) { store.Add(new Mission(store.Count + 1, title, budget)); return store.Count; }
    public void Rename(int id, string title) { }
    public void Cancel(int id) { }
}

// ---------- AFTER: a query ----------
public record GetMissions;
public record MissionSummary(string Title, decimal Budget);

public class GetMissionsHandler(List<Mission> store)
{
    public IReadOnlyList<MissionSummary> Handle(GetMissions query) =>
        store.Select(mission => new MissionSummary(mission.Title, mission.Budget)).ToList();
}

// ---------- AFTER: a command ----------
public record CreateMission(string Title, decimal Budget);

public class CreateMissionHandler(List<Mission> store)
{
    public int Handle(CreateMission command)
    {
        if (command.Budget <= 0) throw new ArgumentException("A budget must be positive.");

        var mission = new Mission(store.Count + 1, command.Title, command.Budget);
        store.Add(mission);
        return mission.Id;
    }
}
