// P01 - Before Clean Architecture: one class does every job.
// Run: dotnet run

using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

Title("1. One method, six jobs");
var manager = new MissionManager();
manager.CreateMission("Booking website", budget: 4500m, clientEmail: "client@hireme.test");

Title("2. Four different subjects, glued together");
var subjects = new Tree("[bold]MissionManager.CreateMission[/]");
subjects.AddNode("[blue]web[/]       job 1");
subjects.AddNode("[green]rules[/]     jobs 2 and 3");
subjects.AddNode("[yellow]database[/]  job 4");
subjects.AddNode("[magenta]outside[/]   jobs 5 and 6: e-mail, log");
AnsiConsole.Write(new Padder(subjects, new Padding(3, 0, 0, 0)));

Title("3. What it costs");
AnsiConsole.MarkupLine("   One method, six jobs. To test job 2 alone (the budget rule), you would also need:");
AnsiConsole.MarkupLine("   [red]a web request[/], [red]a database[/] and [red]an e-mail server[/].");
AnsiConsole.MarkupLine("   And a change to the e-mail text, the SQL or the rule all touch [bold red]this same file[/].");

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

public class MissionManager
{
    public void CreateMission(string title, decimal budget, string clientEmail)
    {
        AnsiConsole.MarkupLine("[blue]1. web      [/]: read the title and the budget from the request");

        if (budget <= 0) throw new ArgumentException("A budget must be positive.");
        AnsiConsole.MarkupLine("[green]2. rule     [/]: the budget is positive");

        decimal fee = budget * 0.10m;
        AnsiConsole.MarkupLine($"[green]3. rule     [/]: the platform fee is {fee:0}");

        string sql = $"INSERT INTO Missions (Title, Budget) VALUES ('{title}', {budget})";
        AnsiConsole.MarkupLine("[yellow]4. database [/]: " + Markup.Escape(sql));

        AnsiConsole.MarkupLine($"[magenta]5. e-mail   [/]: to {clientEmail}, \"Your mission is online\"");

        AnsiConsole.MarkupLine("[magenta]6. log      [/]: mission created");
    }
}
