// P18 - TDD: the test first, then the code. Red, green, tidy up.
// Run: dotnet run
// The same tests are run against the code as it was at each step of the story.
// The checks are real xUnit assertions; in a test project, each test method carries [Fact].

using Spectre.Console;
using Xunit;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;   // same output on every PC

Title("The loop");
AnsiConsole.MarkupLine("   [bold red]RED[/] a failing test ──► [bold green]GREEN[/] the simplest code ──► [bold blue]TIDY UP[/] cleaner code, same tests ──► and again");

Title("Step 1. RED: the test is written, the code is not");
Run(FeeVersions.NotWrittenYet, Tests.A_standard_mission_pays_10_percent);

Title("Step 2. GREEN: the simplest code that makes it pass");
Run(FeeVersions.Simplest, Tests.A_standard_mission_pays_10_percent);

Title("Step 3. RED again: a new rule arrives, so a new test comes first");
Run(FeeVersions.Simplest, Tests.A_standard_mission_pays_10_percent, Tests.A_first_mission_pays_5_percent);

Title("Step 4. GREEN: just enough code for the new rule");
Run(FeeVersions.WithFirstMission, Tests.A_standard_mission_pays_10_percent, Tests.A_first_mission_pays_5_percent);

Title("Step 5. TIDY UP: names instead of numbers. The tests prove nothing broke.");
Run(FeeVersions.Tidied, Tests.A_standard_mission_pays_10_percent, Tests.A_first_mission_pays_5_percent);

// Runs each test against one version of the code and says RED or GREEN.
static void Run(FeeRule fee, params Action<FeeRule>[] tests)
{
    foreach (var test in tests)
    {
        string name = test.Method.Name;
        try
        {
            test(fee);
            AnsiConsole.MarkupLine($"   [bold green]GREEN[/]  {name}");
        }
        catch (NotImplementedException)
        {
            AnsiConsole.MarkupLine($"   [bold red]RED[/]    {name}: [red]the code is not written yet[/]");
        }
        catch (Exception failure)
        {
            // xUnit says what it expected and what it got, on two lines: "Expected: 50" and "Actual: 100.00".
            var details = failure.Message.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                                         .Skip(1)
                                         .Select(line => string.Join(" ", line.Split(' ', StringSplitOptions.RemoveEmptyEntries)));
            AnsiConsole.MarkupLine($"   [bold red]RED[/]    {name}: [red]" + Markup.Escape(string.Join(", ", details)) + "[/]");
        }
    }
}

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

// The fee rule: a budget and "is it the freelancer's first mission?" give the platform fee.
public delegate decimal FeeRule(decimal budget, bool isFirstMission);

// The tests. Each one says what we want, before the code exists.
public static class Tests
{
    public static void A_standard_mission_pays_10_percent(FeeRule fee) =>
        Assert.Equal(100m, fee(1000m, false));

    public static void A_first_mission_pays_5_percent(FeeRule fee) =>
        Assert.Equal(50m, fee(1000m, true));
}

// The code, as it looked at each step.
public static class FeeVersions
{
    // Step 1: nothing yet.
    public static decimal NotWrittenYet(decimal budget, bool isFirstMission) =>
        throw new NotImplementedException();

    // Step 2: the simplest thing that passes the first test.
    public static decimal Simplest(decimal budget, bool isFirstMission) =>
        budget * 0.10m;

    // Step 4: the new rule.
    public static decimal WithFirstMission(decimal budget, bool isFirstMission)
    {
        if (isFirstMission) return budget * 0.05m;
        return budget * 0.10m;
    }

    // Step 5: same behaviour, easier to read.
    private const decimal StandardRate = 0.10m;
    private const decimal FirstMissionRate = 0.05m;

    public static decimal Tidied(decimal budget, bool isFirstMission)
    {
        decimal rate = isFirstMission ? FirstMissionRate : StandardRate;
        return budget * rate;
    }
}
