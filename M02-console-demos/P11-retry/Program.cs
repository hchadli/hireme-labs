// P11 - Retry: a call that fails once often works the second time.
// Run: dotnet run

using Polly;
using Polly.Retry;
using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;   // same output on every PC

Title("WITHOUT retry: one failure and the user sees an error");
var service = new ExchangeRateService(failuresBeforeSuccess: 2);
try
{
    await service.GetRateAsync();
}
catch (HttpRequestException error)
{
    AnsiConsole.MarkupLine($"   [bold red]error shown to the user: {error.Message}[/]");
}

Title("WITH retry: up to 3 more attempts, waiting longer each time");
AnsiConsole.MarkupLine("   call [red]✗[/] ──wait 200 ms──► call [red]✗[/] ──wait 400 ms──► call [green]✓[/]");
AnsiConsole.WriteLine();
service = new ExchangeRateService(failuresBeforeSuccess: 2);

var retry = new ResiliencePipelineBuilder()
    .AddRetry(new RetryStrategyOptions
    {
        MaxRetryAttempts = 3,
        Delay = TimeSpan.FromMilliseconds(200),
        BackoffType = DelayBackoffType.Exponential,     // 200 ms, then 400 ms, then 800 ms
        OnRetry = attempt =>
        {
            AnsiConsole.MarkupLine($"   [yellow]failed, waiting {attempt.RetryDelay.TotalMilliseconds} ms before a new attempt[/]");
            return default;
        },
    })
    .Build();

decimal rate = await retry.ExecuteAsync(async token => await service.GetRateAsync());
AnsiConsole.MarkupLine($"   [bold green]rate received: {rate}, after {service.Calls} calls[/]");

Title("WITH retry, but the service stays down: it gives up");
service = new ExchangeRateService(failuresBeforeSuccess: 99);
try
{
    await retry.ExecuteAsync(async token => await service.GetRateAsync());
}
catch (HttpRequestException)
{
    AnsiConsole.MarkupLine($"   [bold red]gave up after {service.Calls} calls: now the user gets a clear error[/]");
}

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

// Plays the role of another company's API: it fails a few times, then answers.
public class ExchangeRateService(int failuresBeforeSuccess)
{
    public int Calls { get; private set; }

    public async Task<decimal> GetRateAsync()
    {
        Calls++;
        await Task.Delay(20);
        AnsiConsole.MarkupLine($"   call {Calls}");

        if (Calls <= failuresBeforeSuccess) throw new HttpRequestException("The exchange rate service did not answer.");
        return 1.08m;
    }
}
