// P19 - DDD: an object protects its own rules.
//       No public set: one method per reason to change, and the Mission guards its proposals.
// Run: dotnet run

using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

Title("1. ANEMIC: public set everywhere, anyone can break the rules");
var anemic = new AnemicMission { Budget = 4500m };
anemic.Budget = -50;
AnsiConsole.MarkupLine($"   mission.Budget = -50;            [red]accepted: the budget is now {anemic.Budget}[/]");
anemic.Proposals.Add(new AnemicProposal { Freelancer = "Amina", Status = "Accepted" });
anemic.Proposals.Add(new AnemicProposal { Freelancer = "Lucas", Status = "Accepted" });
AnsiConsole.MarkupLine($"   proposal.Status = \"Accepted\";    [red]accepted twice: {anemic.Proposals.Count(p => p.Status == "Accepted")} freelancers hired for one mission[/]");

Title("2. WITH DDD: private set, and one method per reason to change");
var mission = new Mission(id: 7, title: "Booking website", budget: 4500m);
AnsiConsole.MarkupLine("   mission.Budget = -50;            [green]does not compile: error CS0272, the set is private[/]");
try
{
    mission.ChangeBudget(-50m);
}
catch (ArgumentException error)
{
    AnsiConsole.MarkupLine($"   mission.ChangeBudget(-50);       [green]refused: {error.Message}[/]");
}
mission.ChangeBudget(5000m);
AnsiConsole.MarkupLine($"   mission.ChangeBudget(5000);      [green]done: the budget is now {mission.Budget}[/]");

Title("3. The AGGREGATE: the Mission and its proposals, one way in");
mission.Receive(new Proposal(1, "Amina", 4800m));
mission.Receive(new Proposal(2, "Lucas", 4500m));
mission.Receive(new Proposal(3, "Sofia", 5000m));
AnsiConsole.MarkupLine("   the rest of the code ──[yellow]mission.Accept(2)[/]──► [bold]Mission[/] ──► its proposals");
AnsiConsole.MarkupLine("   [grey]nobody changes a proposal directly: the Mission is the root, it checks the rules[/]");
AnsiConsole.WriteLine();
AnsiConsole.MarkupLine("   before:");
Draw(mission);

mission.Accept(proposalId: 2);
AnsiConsole.MarkupLine("   after mission.Accept(2): [bold]one call, four changes, all consistent[/]");
Draw(mission);

try
{
    mission.Accept(proposalId: 3);
}
catch (InvalidOperationException error)
{
    AnsiConsole.MarkupLine($"   mission.Accept(3);               [green]refused: {error.Message}[/]");
}

Title("4. A DOMAIN EVENT: the Mission says what happened, in the past tense");
foreach (var domainEvent in mission.Events)
    AnsiConsole.MarkupLine($"   [yellow]{domainEvent}[/]");
AnsiConsole.MarkupLine("   [grey]another part of the code can react (send an e-mail) without the Mission knowing it[/]");

Title("5. ENTITY or VALUE OBJECT: how do you know two objects are 'the same'?");
var firstMission = new Mission(1, "Logo", 100m);
var secondMission = new Mission(2, "Logo", 100m);
var firstPrice = new Money(100m, "EUR");
var secondPrice = new Money(100m, "EUR");
var same = new Table().Border(TableBorder.Rounded)
    .AddColumn("").AddColumn("Compared by").AddColumn("Example").AddColumn("The same?")
    .AddRow("[bold]Entity[/]", "its identity (Id)", "Mission 1 \"Logo\" and Mission 2 \"Logo\"", firstMission.Id == secondMission.Id ? "[green]yes[/]" : "[red]no: two missions[/]")
    .AddRow("[bold]Value Object[/]", "its value", "Money(100, EUR) and Money(100, EUR)", firstPrice == secondPrice ? "[green]yes: one amount[/]" : "[red]no[/]");
AnsiConsole.Write(new Padder(same, new Padding(3, 0, 0, 0)));

static void Draw(Mission mission)
{
    var proposals = new Tree($"[bold]Mission {mission.Id}[/] \"{mission.Title}\"  budget {mission.Budget}  status [bold]{mission.Status}[/]");
    foreach (var proposal in mission.Proposals)
    {
        string color = proposal.Status switch { "Accepted" => "green", "Rejected" => "red", _ => "grey" };
        proposals.AddNode($"Proposal {proposal.Id}  {proposal.Freelancer,-6} {proposal.Price}  [{color}]{proposal.Status}[/]");
    }
    var aggregate = new Panel(proposals) { Width = 66 }.Header("[yellow] aggregate [/]").BorderColor(Color.Yellow);
    AnsiConsole.Write(new Padder(aggregate, new Padding(3, 0, 0, 0)));
}

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

// ---------- ANEMIC: properties only, no rule ----------
public class AnemicMission
{
    public decimal Budget { get; set; }
    public List<AnemicProposal> Proposals { get; } = [];
}

public class AnemicProposal
{
    public string Freelancer { get; set; } = "";
    public string Status { get; set; } = "Pending";
}

// ---------- WITH DDD ----------

// A value object: no identity, only its value counts.
public record Money(decimal Amount, string Currency);

// A domain event: a fact, named in the past tense.
public record ProposalAccepted(int MissionId, int ProposalId);

// An entity inside the aggregate. Only the Mission changes its status.
public class Proposal(int id, string freelancer, decimal price)
{
    public int Id { get; } = id;
    public string Freelancer { get; } = freelancer;
    public decimal Price { get; } = price;
    public string Status { get; private set; } = "Pending";

    internal void MarkAccepted() => Status = "Accepted";   // internal: reserved for the domain
    internal void MarkRejected() => Status = "Rejected";
}

// The root of the aggregate: every change goes through one of its methods.
public class Mission
{
    private readonly List<Proposal> proposals = [];
    private readonly List<object> events = [];

    public int Id { get; }
    public string Title { get; }
    public decimal Budget { get; private set; }
    public string Status { get; private set; } = "Open";
    public IReadOnlyList<Proposal> Proposals => proposals;
    public IReadOnlyList<object> Events => events;

    public Mission(int id, string title, decimal budget)
    {
        Id = id;
        Title = title;
        ChangeBudget(budget);
    }

    public void ChangeBudget(decimal newBudget)
    {
        if (newBudget <= 0)
            throw new ArgumentException(
                "A budget must be positive.");
        Budget = newBudget;
    }

    public void Receive(Proposal proposal) => proposals.Add(proposal);

    public void Accept(int proposalId)
    {
        if (Status != "Open")
            throw new InvalidOperationException("This mission has already accepted a proposal.");

        foreach (var proposal in proposals)
        {
            if (proposal.Id == proposalId) proposal.MarkAccepted();
            else proposal.MarkRejected();
        }

        Status = "InProgress";
        events.Add(new ProposalAccepted(Id, proposalId));
    }
}
