// Demo D25: you deleted the password and committed. Git kept it.
// The program builds a small Git repository in your temp folder, with a fake password,
// and runs the commands of the slide in it. It needs Git.
using System.Diagnostics;
using System.Text.RegularExpressions;

var repo = Path.Combine(Path.GetTempPath(), "hireme-d25-" + Guid.NewGuid().ToString("N")[..8]);
var settings = Path.Combine(repo, "src", "HireMe.Api", "appsettings.json");
Directory.CreateDirectory(Path.GetDirectoryName(settings)!);

Git("init --quiet");

File.WriteAllText(settings, """
    {
      "ConnectionStrings": {
        "HireMe": "Server=sql-hireme-dev.database.windows.net;Database=HireMe;User Id=hireme;Password=Sup3rSecret!;"
      }
    }
    """);
Commit("feat: add database connection");

File.WriteAllText(settings, """
    {
      "ConnectionStrings": {
      }
    }
    """);
Commit("fix: remove password from appsettings");

Console.WriteLine("1. the file today, after the \"fix\" commit");
var occurrences = Regex.Matches(File.ReadAllText(settings), "Sup3rSecret").Count;
Console.WriteLine($"   \"Sup3rSecret\" in src/HireMe.Api/appsettings.json: {occurrences}");

Console.WriteLine("2. the history");
Console.WriteLine("   $ git log --oneline -S \"Sup3rSecret\"");
foreach (var line in Git("log --oneline -S Sup3rSecret").Split('\n', StringSplitOptions.RemoveEmptyEntries))
    Console.WriteLine("   " + line.TrimEnd());

Console.WriteLine("3. the file as it was one commit ago");
Console.WriteLine("   $ git show HEAD~1:src/HireMe.Api/appsettings.json");
var old = Git("show HEAD~1:src/HireMe.Api/appsettings.json");
Console.WriteLine("   " + Regex.Match(old, "Password=[^;]*").Value);

Console.WriteLine();
Console.WriteLine("The repository is still there, to type the commands yourself:");
Console.WriteLine("   cd " + repo);

void Commit(string message)
{
    Git("add .");
    Git($"-c user.name=Demo -c user.email=demo@hireme.test -c commit.gpgsign=false commit --quiet -m \"{message}\"");
}

string Git(string arguments)
{
    var start = new ProcessStartInfo("git", "--no-pager " + arguments)
    {
        WorkingDirectory = repo,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    };
    using var process = Process.Start(start)!;
    var output = process.StandardOutput.ReadToEnd();
    var error = process.StandardError.ReadToEnd();
    process.WaitForExit();
    if (process.ExitCode != 0) throw new InvalidOperationException($"git {arguments}: {error}");
    return output;
}
