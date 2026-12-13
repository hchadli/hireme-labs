// P02 - Clean Architecture: four projects, and the arrows point inward.
// Run: dotnet run --project HireMe.Api
// (HireMe.Api is a console here, to keep the demo to one command. In your lab it is a web API.)

using HireMe.Application;
using HireMe.Domain;
using HireMe.Infrastructure;
using Spectre.Console;
using Spectre.Console.Rendering;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

Title("The picture: every arrow points inward");
var domain = new Panel("[bold]Domain[/]  the business objects and their rules").BorderColor(Color.Green);
var application = Ring("[bold]Application[/]  the use cases", domain, Color.Yellow);
var infrastructure = Ring("[bold]Infrastructure[/]  storage, e-mails, other services", application, Color.Orange1);
var api = Ring("[bold]Api[/]  the endpoints, starts everything", infrastructure, Color.Red);
AnsiConsole.Write(new Padder(api, new Padding(3, 0, 0, 0)));
AnsiConsole.MarkupLine("   [green]No arrow leaves Domain, and no arrow points outward.[/]");

Title("1. Who references whom (read from the compiled projects)");
ShowReferences(typeof(Mission));
ShowReferences(typeof(GetMissionsHandler));
ShowReferences(typeof(InMemoryMissionRepository));
ShowReferences(typeof(Program));

Title("2. The use case runs without knowing how missions are stored");
IMissionRepository repository = new InMemoryMissionRepository();   // the only line that names the storage
var handler = new GetMissionsHandler(repository);

foreach (var summary in handler.Handle(new GetMissions()))
    AnsiConsole.MarkupLine($"   [green]{summary.Title} ({summary.Budget})[/]");

Title("3. What the handler sees");
string asked = typeof(GetMissionsHandler).GetConstructors()[0].GetParameters()[0].ParameterType.Name;
AnsiConsole.MarkupLine($"   the handler asks for: [bold yellow]{asked}[/]");
AnsiConsole.MarkupLine($"   it received         : [bold orange1]{repository.GetType().Name}[/]");
AnsiConsole.MarkupLine("   [grey]Application declares the interface; Infrastructure provides the class.[/]");

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

static Panel Ring(string label, IRenderable inside, Color color) =>
    new Panel(new Rows(new Markup(label), new Markup("[bold]↓ knows[/]"), inside)).BorderColor(color);

static void ShowReferences(Type type)
{
    var assembly = type.Assembly;
    var references = assembly.GetReferencedAssemblies()
                             .Select(reference => reference.Name!)
                             .Where(name => name.StartsWith("HireMe."))
                             .Order()
                             .ToList();

    string text = references.Count == 0 ? "[bold green]nothing[/]" : string.Join(", ", references);
    AnsiConsole.MarkupLine($"   [bold]{assembly.GetName().Name,-22}[/] -> {text}");
}
