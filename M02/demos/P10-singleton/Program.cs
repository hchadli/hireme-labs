// P10 - Singleton: one single instance for the whole application.
// Run: dotnet run

using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

Title("The classic way: the class guards its own single instance");
var first = MissionCounter.Instance;
var second = MissionCounter.Instance;
first.Add();
second.Add();
AnsiConsole.MarkupLine($"   [green]same object: {ReferenceEquals(first, second)}, count: {MissionCounter.Instance.Count}[/]");
AnsiConsole.MarkupLine("   [red]every class that writes 'MissionCounter.Instance' is tied to this exact class[/]");

Title("Today's way: the container keeps the single instance");
var services = new ServiceCollection();
services.AddSingleton<IMissionCounter, ContainerCounter>();
using var provider = services.BuildServiceProvider();

var third = provider.GetRequiredService<IMissionCounter>();
var fourth = provider.GetRequiredService<IMissionCounter>();
third.Add();
fourth.Add();
AnsiConsole.MarkupLine($"   [green]same object: {ReferenceEquals(third, fourth)}, count: {third.Count}[/]");

Title("In a test: swap it in one line");
var testServices = new ServiceCollection();
testServices.AddSingleton<IMissionCounter, FakeCounter>();
using var testProvider = testServices.BuildServiceProvider();
AnsiConsole.MarkupLine($"   [green]the test receives: {testProvider.GetRequiredService<IMissionCounter>().GetType().Name}[/]");

Title("Side by side");
var compare = new Table().Border(TableBorder.Rounded)
    .AddColumn("").AddColumn("Classic Singleton").AddColumn("AddSingleton")
    .AddRow("Only one instance", "[green]yes[/]", "[green]yes[/]")
    .AddRow("Who decides", "the class itself", "Program.cs")
    .AddRow("Replaceable in a test", "[red]no[/]", "[green]yes[/]");
AnsiConsole.Write(new Padder(compare, new Padding(3, 0, 0, 0)));

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

// The classic Singleton pattern: a private constructor and a static door.
public class MissionCounter
{
    public static MissionCounter Instance { get; } = new MissionCounter();

    private MissionCounter() { }

    public int Count { get; private set; }
    public void Add() => Count++;
}

public interface IMissionCounter
{
    int Count { get; }
    void Add();
}

// An ordinary class. "Only one" is decided in Program.cs, not here.
public class ContainerCounter : IMissionCounter
{
    public int Count { get; private set; }
    public void Add() => Count++;
}

public class FakeCounter : IMissionCounter
{
    public int Count => 42;
    public void Add() { }
}
