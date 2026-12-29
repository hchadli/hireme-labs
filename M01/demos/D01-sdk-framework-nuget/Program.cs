// Demo D01: SDK, framework, NuGet. Three words for "code you did not write".
// The program reads its own project file, asks the dotnet command what is installed on this machine,
// then shows where three pieces of code really live on disk.
using System.Diagnostics;
using System.Xml.Linq;
using FluentValidation;
using Spectre.Console;

var projectFile = FindProjectFile();
var project = XDocument.Load(projectFile).Root!;
var projectSdk = project.Attribute("Sdk")!.Value;
var targetFramework = project.Descendants("TargetFramework").First().Value;
var packages = project.Descendants("PackageReference")
    .Select(p => (Name: p.Attribute("Include")!.Value, Version: p.Attribute("Version")!.Value))
    .ToList();

// ── 1. What this project asks for ──
AnsiConsole.Write(new Rule($"[bold]1. What this project asks for, in {Path.GetFileName(projectFile)}[/]").LeftJustified());
var asks = new Table().Border(TableBorder.Rounded).AddColumn("Word").AddColumn("In the .csproj").AddColumn("Meaning");
asks.AddRow("[blue]SDK[/]", $"Sdk=\"{projectSdk}\"", "the tools that build it");
asks.AddRow("[green]Framework[/]", $"TargetFramework {targetFramework}", "code shipped with .NET");
foreach (var package in packages)
    asks.AddRow("[darkorange]NuGet[/]", $"{package.Name} {package.Version}", "extra code, downloaded");
AnsiConsole.Write(asks);
AnsiConsole.WriteLine();

// ── 2. What is installed on this machine ──
AnsiConsole.Write(new Rule("[bold]2. What is on this machine[/]").LeftJustified());
var sdkInUse = Dotnet("--version").FirstOrDefault() ?? "";
var tree = new Tree("[bold].NET on this PC[/]");

var sdkNode = tree.AddNode("[blue bold]SDK[/] [grey]the kitchen: the tools (dotnet --list-sdks)[/]");
foreach (var line in Dotnet("--list-sdks"))
{
    var version = line.Split(' ')[0];
    sdkNode.AddNode(version == sdkInUse ? $"[blue]{version}[/]  [grey]<-- builds this project[/]" : version);
}

var frameworkNode = tree.AddNode("[green bold]Frameworks[/] [grey]the cupboard: shipped with .NET (dotnet --list-runtimes)[/]");
var runningOn = Environment.Version.ToString();
foreach (var group in Dotnet("--list-runtimes").Select(l => l.Split(' ')).GroupBy(p => p[0], p => p[1]))
{
    var what = group.Key switch
    {
        "Microsoft.NETCore.App" => "the base: lists, files, dates, text",
        "Microsoft.AspNetCore.App" => "the web: ASP.NET Core",
        "Microsoft.WindowsDesktop.App" => "Windows desktop windows",
        _ => "",
    };
    var node = frameworkNode.AddNode($"[green]{group.Key}[/]  [grey]{what}[/]");
    // Only the versions of the .NET this program runs on; older ones are counted.
    var current = group.Where(v => v.StartsWith(Environment.Version.Major + ".")).ToList();
    foreach (var version in current)
        node.AddNode(group.Key == "Microsoft.NETCore.App" && version == runningOn
            ? $"{version}  [grey]<-- this program is running on it[/]" : version);
    if (group.Count() > current.Count)
        node.AddNode($"[grey]and {group.Count() - current.Count} older version(s)[/]");
}

var nugetNode = tree.AddNode("[darkorange bold]NuGet[/] [grey]the shop: chosen by this project, one line each[/]");
foreach (var package in packages)
    nugetNode.AddNode($"[darkorange]{package.Name}[/] {package.Version}");

AnsiConsole.Write(tree);
AnsiConsole.WriteLine();

// ── 3. The proof: where the code lives on disk ──
AnsiConsole.Write(new Rule("[bold]3. Proof: where three pieces of code live on disk[/]").LeftJustified());
var sdkFolder = Dotnet("--list-sdks").First(l => l.StartsWith(sdkInUse)).Split('[')[1].TrimEnd(']');
var compiler = Path.Combine(sdkFolder, sdkInUse, "Roslyn", "bincore", "csc.dll");
Where("[blue]SDK[/]      ", "the C# compiler", File.Exists(compiler) ? compiler : sdkFolder);
Where("[green]Framework[/]", "Console.WriteLine", typeof(Console).Assembly.Location);
Where("[darkorange]NuGet[/]    ", "AbstractValidator", Path.GetRelativePath(
    Path.GetDirectoryName(projectFile)!, typeof(AbstractValidator<>).Assembly.Location) + "   (in this project)");
AnsiConsole.MarkupLine("The [blue]SDK[/] and the [green]framework[/] are in the dotnet folder: installed once, shared.");
AnsiConsole.MarkupLine("The [darkorange]NuGet[/] package was copied into this project: it belongs to it alone.");

static void Where(string from, string code, string file)
{
    AnsiConsole.MarkupLine($"   {from}  {code}");
    AnsiConsole.MarkupLineInterpolated($"  [grey]{file}[/]");
}

static string[] Dotnet(string arguments)
{
    var start = new ProcessStartInfo("dotnet", arguments) { RedirectStandardOutput = true };
    using var process = Process.Start(start)!;
    var output = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    return output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

// `dotnet run` starts in the project folder; when started another way, walk up from the program's folder.
static string FindProjectFile()
{
    foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        for (var folder = new DirectoryInfo(start); folder is not null; folder = folder.Parent)
            if (folder.GetFiles("*.csproj").FirstOrDefault() is { } file)
                return file.FullName;
    throw new FileNotFoundException("No .csproj found: run this demo with dotnet run, from its folder.");
}
