// P15 - Mapping libraries: copying an object into another one, five ways, and how long each takes.
// Run: dotnet run -c Release      (Release, otherwise the timings mean nothing)

using System.Diagnostics;
using AutoMapper;
using Mapster;
using Microsoft.Extensions.Logging.Abstractions;
using Nelibur.ObjectMapper;
using Riok.Mapperly.Abstractions;
using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;   // same output on every PC

const int Times = 2_000_000;
const int Rounds = 7;
var mission = new Mission { Id = 7, Title = "Booking website", Budget = 4500m, InternalNote = "client pays late" };

// --- each library is set up once, as it would be at startup ---
var autoMapper = new MapperConfiguration(setup => setup.CreateMap<Mission, MissionSummary>(), NullLoggerFactory.Instance).CreateMapper();
TinyMapper.Bind<Mission, MissionSummary>();
var mapperly = new MissionMapper();

Title("1. The same result, five ways");
AnsiConsole.MarkupLine("   Mission (4 fields, one is private) ──[green]map[/]──► MissionSummary (3 fields, for the screen)");
AnsiConsole.WriteLine();
Show("by hand", ByHand(mission));
Show("Mapperly", mapperly.ToSummary(mission));
Show("Mapster", mission.Adapt<MissionSummary>());
Show("AutoMapper", autoMapper.Map<MissionSummary>(mission));
Show("TinyMapper", TinyMapper.Map<MissionSummary>(mission));

Title($"2. Time for {Times:N0} mappings, best of {Rounds} rounds");
double byHand = Measure("by hand", () => ByHand(mission), reference: null);
double mapperlyTime = Measure("Mapperly", () => mapperly.ToSummary(mission), byHand);
double mapsterTime = Measure("Mapster", () => mission.Adapt<MissionSummary>(), byHand);
double autoMapperTime = Measure("AutoMapper", () => autoMapper.Map<MissionSummary>(mission), byHand);
double tinyMapperTime = Measure("TinyMapper", () => TinyMapper.Map<MissionSummary>(mission), byHand);

Title("3. The same times, as a picture (milliseconds: shorter is faster)");
var chart = new BarChart().Width(60).LeftAlignLabel()
    .AddItem("by hand", Math.Round(byHand), Color.Green)
    .AddItem("Mapperly", Math.Round(mapperlyTime), Color.Green)
    .AddItem("Mapster", Math.Round(mapsterTime), Color.Yellow)
    .AddItem("TinyMapper", Math.Round(tinyMapperTime), Color.Yellow)
    .AddItem("AutoMapper", Math.Round(autoMapperTime), Color.Red);
AnsiConsole.Write(new Padder(chart, new Padding(3, 0, 0, 0)));

Title("4. What it means");
AnsiConsole.MarkupLine("   [bold]One screen maps about 20 objects: even the slowest takes far less than a millisecond.[/]");
AnsiConsole.MarkupLine("   Choose for safety: [green]Mapperly reports a forgotten field while the project compiles[/].");

static MissionSummary ByHand(Mission mission) =>
    new MissionSummary { Id = mission.Id, Title = mission.Title, Budget = mission.Budget };

static void Show(string name, MissionSummary summary) =>
    AnsiConsole.MarkupLine($"   [bold]{name,-10}[/]: [green]{summary.Id} | {summary.Title} | {summary.Budget}[/]");

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

static double Measure(string name, Func<MissionSummary> map, double? reference)
{
    for (int i = 0; i < 500_000; i++) map();          // warm-up: let .NET optimise the code first

    double milliseconds = double.MaxValue;            // keep the best round: the least disturbed one
    for (int round = 0; round < Rounds; round++)
    {
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < Times; i++) map();
        milliseconds = Math.Min(milliseconds, watch.Elapsed.TotalMilliseconds);
    }

    string comparison = reference is null ? "the reference" : $"{milliseconds / reference.Value:0.0} x by hand";
    AnsiConsole.MarkupLine($"   [bold]{name,-10}[/]: {milliseconds,6:0} ms   [grey]{comparison}[/]");
    return milliseconds;
}

// What the database holds: every field, including one the screen must not show.
public class Mission
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public decimal Budget { get; set; }
    public string InternalNote { get; set; } = "";
}

// What the screen receives.
public class MissionSummary
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public decimal Budget { get; set; }
}

// Mapperly writes the body of this method while the project compiles.
[Riok.Mapperly.Abstractions.Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class MissionMapper
{
    public partial MissionSummary ToSummary(Mission mission);
}
