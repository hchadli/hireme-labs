// P07 - Strategy: the rule that varies becomes an object you can swap.
// Run: dotnet run

using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

decimal budget = 1000m;

Title("BEFORE: one method, one 'if' per rule");
AnsiConsole.MarkupLine($"   standard      : {FeeBefore(budget, "standard"):0}");
AnsiConsole.MarkupLine($"   first-mission : {FeeBefore(budget, "first-mission"):0}");
AnsiConsole.MarkupLine("   [red]a fourth rule means opening this method again, and re-testing the three others[/]");

Title("AFTER: one class per rule, the calculator does not change");
AnsiConsole.MarkupLine("   FeeCalculator ──► [yellow]IFeePolicy[/] ◄── [green]StandardFee[/], [green]FirstMissionFee[/], [green]ShortMissionFee[/]");
AnsiConsole.WriteLine();
ShowFee(new StandardFee(), budget);
ShowFee(new FirstMissionFee(), budget);
ShowFee(new ShortMissionFee(), budget);

Title("A new rule: a new class, nothing else touched");
ShowFee(new CharityFee(), budget);

Title("The fee on a mission of 1000, rule by rule");
var chart = new BarChart().Width(60).LeftAlignLabel()
    .AddItem("StandardFee", 100, Color.Blue)
    .AddItem("FirstMissionFee", 50, Color.Green)
    .AddItem("ShortMissionFee", 25, Color.Yellow)
    .AddItem("CharityFee", 0, Color.Grey);
AnsiConsole.Write(new Padder(chart, new Padding(3, 0, 0, 0)));

static void ShowFee(IFeePolicy policy, decimal budget)
{
    var calculator = new FeeCalculator(policy);
    AnsiConsole.MarkupLine($"   [green]{policy.GetType().Name,-16}: {calculator.FeeFor(budget):0}[/]");
}

static decimal FeeBefore(decimal budget, string kind)
{
    if (kind == "standard") return budget * 0.10m;
    if (kind == "first-mission") return budget * 0.05m;
    if (kind == "short-mission") return 25m;
    throw new ArgumentException("Unknown kind of fee.");
}

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

public interface IFeePolicy
{
    decimal FeeFor(decimal budget);
}

public class StandardFee : IFeePolicy
{
    public decimal FeeFor(decimal budget) => budget * 0.10m;
}

public class FirstMissionFee : IFeePolicy
{
    public decimal FeeFor(decimal budget) => budget * 0.05m;
}

public class ShortMissionFee : IFeePolicy
{
    public decimal FeeFor(decimal budget) => 25m;
}

public class CharityFee : IFeePolicy
{
    public decimal FeeFor(decimal budget) => 0m;
}

// The calculator knows THAT there is a rule, not WHICH one.
public class FeeCalculator(IFeePolicy policy)
{
    public decimal FeeFor(decimal budget) => Math.Round(policy.FeeFor(budget), 2);
}
