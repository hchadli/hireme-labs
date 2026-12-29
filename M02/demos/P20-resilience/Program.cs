// P20 - Resilience: what to do when another service is slow or down.
//       The ways to wait between retries (backoff), three other mechanisms, the Polly library,
//       and the package Microsoft ships for HttpClient. Retry itself is in demo P11.
// Run: dotnet run

using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Polly.CircuitBreaker;
using Polly.Fallback;
using Polly.Retry;
using Polly.Timeout;
using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;   // same output on every PC

Title("The four mechanisms");
var mechanisms = new Table().Border(TableBorder.Rounded)
    .AddColumn("Mechanism").AddColumn("The problem").AddColumn("What it does")
    .AddRow("[bold]Retry + backoff[/]", "a failure that lasts a second", "tries again; the backoff says how long to wait")
    .AddRow("[bold]Timeout[/]", "a service that never answers", "stops waiting after a limit")
    .AddRow("[bold]Circuit breaker[/]", "a service that is down for minutes", "stops calling it for a while")
    .AddRow("[bold]Fallback[/]", "no answer at all", "gives a replacement answer");
AnsiConsole.Write(new Padder(mechanisms, new Padding(3, 0, 0, 0)));

// ---------------------------------------------------------------------------------------------
Title("1. RETRY, and how long to wait between attempts: the BACKOFF");
AnsiConsole.MarkupLine("   [red]✗[/] = an attempt that fails      [yellow]█[/] = 50 ms of waiting      (4 retries, read from Polly)");
AnsiConsole.WriteLine();
await ShowBackoff("Constant", DelayBackoffType.Constant, jitter: false, "always the same wait");
await ShowBackoff("Linear", DelayBackoffType.Linear, jitter: false, "a little longer each time");
await ShowBackoff("Exponential", DelayBackoffType.Exponential, jitter: false, "twice as long each time");
AnsiConsole.WriteLine();
AnsiConsole.MarkupLine("   [bold]Exponential + jitter[/]: a random part is added, so 1000 clients do not all retry at the same instant.");
await ShowBackoff("client A", DelayBackoffType.Exponential, jitter: true, "random: changes on every run");
await ShowBackoff("client B", DelayBackoffType.Exponential, jitter: true, "random: changes on every run");

// Runs a real Polly retry against a service that always fails, and draws the waits Polly chose.
static async Task ShowBackoff(string name, DelayBackoffType type, bool jitter, string comment)
{
    var waits = new List<double>();
    var retry = new ResiliencePipelineBuilder()
        .AddRetry(new RetryStrategyOptions
        {
            MaxRetryAttempts = 4,
            Delay = TimeSpan.FromMilliseconds(50),
            BackoffType = type,
            UseJitter = jitter,
            OnRetry = attempt =>
            {
                waits.Add(attempt.RetryDelay.TotalMilliseconds);
                return default;
            },
        })
        .Build();

    try
    {
        await retry.ExecuteAsync(token => ValueTask.FromException(new HttpRequestException("down")));
    }
    catch (HttpRequestException)
    {
        // expected: the service never answers, we only wanted to see the waits
    }

    string picture = "[red]✗[/]" + string.Concat(waits.Select(wait => "[yellow]" + new string('█', Math.Max(1, (int)Math.Round(wait / 50))) + "[/][red]✗[/]"));
    string numbers = string.Join(", ", waits.Select(wait => wait.ToString("0")));
    AnsiConsole.MarkupLine($"   {name,-12} {picture}   [grey]{numbers} ms: {comment}[/]");
}

// ---------------------------------------------------------------------------------------------
Title("2. TIMEOUT: stop waiting");
AnsiConsole.MarkupLine("   call ──► the service takes 5 seconds...   [yellow]limit: 300 ms[/] ──► [red]give up[/]");
AnsiConsole.WriteLine();

var timeout = new ResiliencePipelineBuilder()
    .AddTimeout(TimeSpan.FromMilliseconds(300))
    .Build();

var slowService = new ExchangeRateService { Slow = true };
try
{
    await timeout.ExecuteAsync(async token => await slowService.GetRateAsync(token));
}
catch (TimeoutRejectedException)
{
    AnsiConsole.MarkupLine("   [bold red]gave up after 300 ms: the user is not left waiting 5 seconds[/]");
}

// ---------------------------------------------------------------------------------------------
Title("3. CIRCUIT BREAKER: stop calling a service that is down");
AnsiConsole.MarkupLine("   [green]CLOSED[/] ──too many failures──► [red]OPEN[/] ──after a pause──► [yellow]HALF-OPEN[/] ──one call works──► [green]CLOSED[/]");
var states = new Table().Border(TableBorder.Rounded)
    .AddColumn("State").AddColumn("What happens to a call").AddColumn("It leaves this state when")
    .AddRow("[green]CLOSED[/]", "it passes", "too many calls fail")
    .AddRow("[red]OPEN[/]", "refused at once: the service is not called", "the pause is over")
    .AddRow("[yellow]HALF-OPEN[/]", "one test call passes", "it works: CLOSED. It fails: OPEN again");
AnsiConsole.Write(new Padder(states, new Padding(3, 0, 0, 0)));
var news = new List<string>();   // what the circuit breaker tells us, shown after the call that caused it

var breaker = new ResiliencePipelineBuilder()
    .AddCircuitBreaker(new CircuitBreakerStrategyOptions
    {
        FailureRatio = 0.5,                          // opens when half of the calls fail...
        MinimumThroughput = 4,                       // ...once there were at least 4 calls
        SamplingDuration = TimeSpan.FromSeconds(10),
        BreakDuration = TimeSpan.FromSeconds(1),     // stays open for 1 second
        OnOpened = _ => Note("      [bold red]too many failures: the circuit is now OPEN, the service gets a rest[/]"),
        OnHalfOpened = _ => Note("      [bold yellow]the pause was over: the circuit was HALF-OPEN, this call was the test[/]"),
        OnClosed = _ => Note("      [bold green]the test worked: the circuit is CLOSED again[/]"),
    })
    .Build();

var service = new ExchangeRateService { Down = true };
for (int call = 1; call <= 6; call++) await CallThroughBreaker(call);

AnsiConsole.MarkupLine("   [grey]... 1.2 seconds pass, and the service is repaired ...[/]");
await Task.Delay(1200);
service.Down = false;
for (int call = 7; call <= 8; call++) await CallThroughBreaker(call);

AnsiConsole.MarkupLine($"   [bold]8 calls asked, {service.Calls} reached the service: the 2 others were refused without disturbing it[/]");

async Task CallThroughBreaker(int call)
{
    try
    {
        decimal rate = await breaker.ExecuteAsync(async token => await service.GetRateAsync(token));
        AnsiConsole.MarkupLine($"   call {call}: [green]the service answered {rate}[/]");
    }
    catch (BrokenCircuitException)
    {
        AnsiConsole.MarkupLine($"   call {call}: [red]refused at once, the service was not called[/]");
    }
    catch (HttpRequestException)
    {
        AnsiConsole.MarkupLine($"   call {call}: [yellow]the service was called, and failed[/]");
    }

    foreach (string line in news) AnsiConsole.MarkupLine(line);
    news.Clear();
}

ValueTask Note(string line)
{
    news.Add(line);
    return default;
}

// ---------------------------------------------------------------------------------------------
Title("4. FALLBACK: a replacement answer");
AnsiConsole.MarkupLine("   call ──► [red]the service is down[/] ──► [green]answer with yesterday's rate[/]");
AnsiConsole.WriteLine();

var fallback = new ResiliencePipelineBuilder<decimal>()
    .AddFallback(new FallbackStrategyOptions<decimal>
    {
        ShouldHandle = new PredicateBuilder<decimal>().Handle<HttpRequestException>(),
        FallbackAction = _ => Outcome.FromResultAsValueTask(1.07m),     // yesterday's rate, kept in memory
    })
    .Build();

var deadService = new ExchangeRateService { Down = true };
decimal answer = await fallback.ExecuteAsync(async token => await deadService.GetRateAsync(token));
AnsiConsole.MarkupLine($"   [bold green]rate used: {answer}[/]   [yellow]<- not today's rate, but the page is displayed[/]");

// ---------------------------------------------------------------------------------------------
Title("5. ALREADY IN .NET: one line on an HttpClient");
AnsiConsole.MarkupLine("   services.AddHttpClient(\"rates\").[bold green]AddStandardResilienceHandler()[/];");
AnsiConsole.MarkupLine("   [grey]package Microsoft.Extensions.Http.Resilience, written by Microsoft, built on Polly[/]");
AnsiConsole.WriteLine();
AnsiConsole.MarkupLine("   what the line installs around every call, from the outside in:");

var defaults = new HttpStandardResilienceOptions();
var layers = new Tree("[bold]your call[/]");
layers.AddNode($"[blue]rate limiter[/]     not too many calls at the same time")
      .AddNode($"[blue]total timeout[/]    {defaults.TotalRequestTimeout.Timeout.TotalSeconds} s for everything, retries included")
      .AddNode($"[blue]retry[/]            {defaults.Retry.MaxRetryAttempts} more attempts, {defaults.Retry.BackoffType} wait starting at {defaults.Retry.Delay.TotalSeconds} s")
      .AddNode($"[blue]circuit breaker[/]  opens at {defaults.CircuitBreaker.FailureRatio:P0} of failures, for {defaults.CircuitBreaker.BreakDuration.TotalSeconds} s")
      .AddNode($"[blue]attempt timeout[/]  {defaults.AttemptTimeout.Timeout.TotalSeconds} s for one attempt")
      .AddNode("[bold]the other service[/]");
AnsiConsole.Write(new Padder(layers, new Padding(3, 0, 0, 0)));
AnsiConsole.MarkupLine("   [grey]these numbers are read from the package: they are its default settings[/]");
AnsiConsole.WriteLine();

// Proof: a real HttpClient, a server that answers "503 unavailable" twice, then "200 OK".
var fakeServer = new FakeServer(failuresBeforeSuccess: 2);
var services = new ServiceCollection();
services.AddHttpClient("rates")
        .ConfigurePrimaryHttpMessageHandler(() => fakeServer)
        .AddStandardResilienceHandler(options => options.Retry.Delay = TimeSpan.FromMilliseconds(100));   // shorter wait, for the demo

using var provider = services.BuildServiceProvider();
HttpClient client = provider.GetRequiredService<IHttpClientFactory>().CreateClient("rates");

HttpResponseMessage response = await client.GetAsync("http://rates.hireme.test/eur-usd");
AnsiConsole.MarkupLine($"   [bold green]the code made 1 call and received {(int)response.StatusCode} {response.StatusCode}[/]");
AnsiConsole.MarkupLine($"   the server was called {fakeServer.Calls} times: [yellow]the 2 failures were retried without one line of our own[/]");

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

// Plays the role of another company's API.
public class ExchangeRateService
{
    public bool Down { get; set; }
    public bool Slow { get; set; }
    public int Calls { get; private set; }

    public async Task<decimal> GetRateAsync(CancellationToken token)
    {
        Calls++;
        await Task.Delay(Slow ? 5000 : 20, token);

        if (Down) throw new HttpRequestException("The exchange rate service did not answer.");
        return 1.08m;
    }
}

// Plays the role of a web server: no network is used.
public class FakeServer(int failuresBeforeSuccess) : HttpMessageHandler
{
    public int Calls { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Calls++;
        var status = Calls <= failuresBeforeSuccess ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK;
        return Task.FromResult(new HttpResponseMessage(status));
    }
}
