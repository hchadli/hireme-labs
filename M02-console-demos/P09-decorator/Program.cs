// P09 - Decorator: add behaviour AROUND an object without changing it.
// Run: dotnet run

using System.Diagnostics;
using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

Title("The reader alone");
IMissionReader reader = new MissionReader();
Show(reader.GetTitles());

Title("The same reader, wrapped in a logger");
reader = new LoggingMissionReader(new MissionReader());
Show(reader.GetTitles());

Title("Wrapped twice: a timer around the logger around the reader");
var core = new Panel("[bold green]MissionReader[/]  reads the missions").BorderColor(Color.Green);
var logging = new Panel(new Rows(new Markup("[bold yellow]LoggingMissionReader[/]  writes a log before and after"), core)).BorderColor(Color.Yellow);
var timing = new Panel(new Rows(new Markup("[bold blue]TimingMissionReader[/]  measures the time"), logging)).BorderColor(Color.Blue);
AnsiConsole.Write(new Padder(timing, new Padding(3, 0, 0, 0)));

reader = new TimingMissionReader(new LoggingMissionReader(new MissionReader()));
Show(reader.GetTitles());

Title("What did not change");
AnsiConsole.MarkupLine("   [bold]MissionReader was never modified. The caller still sees an IMissionReader.[/]");

static void Show(IReadOnlyList<string> titles) => AnsiConsole.MarkupLine($"   [green]result: {string.Join(", ", titles)}[/]");

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

public interface IMissionReader
{
    IReadOnlyList<string> GetTitles();
}

public class MissionReader : IMissionReader
{
    public IReadOnlyList<string> GetTitles()
    {
        Thread.Sleep(120);   // plays the role of a database call
        return ["Logo redesign", "Booking website"];
    }
}

// A decorator IS an IMissionReader and HAS an IMissionReader.
public class LoggingMissionReader(IMissionReader inner) : IMissionReader
{
    public IReadOnlyList<string> GetTitles()
    {
        Log("   [log] reading the missions");
        var titles = inner.GetTitles();
        Log($"   [log] {titles.Count} missions read");
        return titles;
    }

    // Same text as Console.WriteLine, in yellow.
    private static void Log(string line) => AnsiConsole.MarkupLine("[yellow]" + Markup.Escape(line) + "[/]");
}

public class TimingMissionReader(IMissionReader inner) : IMissionReader
{
    public IReadOnlyList<string> GetTitles()
    {
        var watch = Stopwatch.StartNew();
        var titles = inner.GetTitles();
        AnsiConsole.MarkupLine("[blue]" + Markup.Escape($"   [time] more than 100 ms: {watch.ElapsedMilliseconds > 100}") + "[/]");
        return titles;
    }
}
