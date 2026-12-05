// Demo D24: a job that runs without any request, and an outside call that gives up after 30 seconds.
// Step 3 really waits 30 seconds: that is the point of the slide.
using System.Diagnostics;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.ClearProviders();
builder.Configuration["ExchangeRates:BaseUrl"] = "https://rates.example/";
builder.Services.AddSingleton<InvoiceStore>();

// ── On the slide: layer: API startup (Program.cs) ──
builder.Services.AddHostedService<OverdueInvoiceSweep>();     // runs every hour
builder.Services.AddHttpClient<IExchangeRateClient, ExchangeRateClient>(client =>
        client.BaseAddress = new Uri(builder.Configuration["ExchangeRates:BaseUrl"]!))
    .AddStandardResilienceHandler();                          // retries + timeouts
// ───────────────────────────────────────────────

// Demo only: a fake rate API that never answers, in this process. No network is used.
var rateApi = new RateApiThatNeverAnswers();
builder.Services.ConfigureHttpClientDefaults(http =>
    http.ConfigurePrimaryHttpMessageHandler(() => rateApi));

using var host = builder.Build();

Console.WriteLine("1. the host starts. Nobody sends a request, and the sweep runs anyway:");
await host.StartAsync();
await OverdueInvoiceSweep.FirstSweep.Task;

Console.WriteLine("2. the timeouts in force:");
var options = host.Services.GetRequiredService<IOptionsMonitor<HttpStandardResilienceOptions>>()
    .Get("IExchangeRateClient-standard");
using (var plain = new HttpClient())
    Console.WriteLine($"   a plain HttpClient waits                 : {plain.Timeout}");
Console.WriteLine($"   with AddStandardResilienceHandler, in all: {options.TotalRequestTimeout.Timeout}");
Console.WriteLine($"   each attempt                             : {options.AttemptTimeout.Timeout}, retried up to {options.Retry.MaxRetryAttempts} times");

Console.WriteLine("3. calling a rate API that never answers. Wait 30 seconds...");
var rates = host.Services.GetRequiredService<IExchangeRateClient>();
var clock = Stopwatch.StartNew();
try
{
    var rate = await rates.GetRateAsync("USD", CancellationToken.None);
    Console.WriteLine($"   rate = {rate}");
}
catch (Exception ex)
{
    Console.WriteLine($"   {ex.GetType().FullName}: {ex.Message}");
}
Console.WriteLine(FormattableString.Invariant(
    $"   gave up after {clock.Elapsed.TotalSeconds:0.0} s, {rateApi.Calls} attempts"));

await host.StopAsync();

public record Invoice(int Id, decimal Amount, DateTime DueAt, DateTime? PaidAt);

/// <summary>In-memory stand-in for the database: one overdue invoice, one paid, one not due yet.</summary>
public class InvoiceStore
{
    public List<Invoice> Invoices { get; } =
    [
        new(1, 1200m, DateTime.UtcNow.AddDays(-15), PaidAt: null),
        new(2, 800m, DateTime.UtcNow.AddDays(-15), PaidAt: DateTime.UtcNow.AddDays(-20)),
        new(3, 950m, DateTime.UtcNow.AddDays(25), PaidAt: null),
    ];
}

// layer: Infrastructure (hosted service). The host starts it and stops it with the application.
public class OverdueInvoiceSweep(InvoiceStore store) : BackgroundService
{
    public static readonly TaskCompletionSource FirstSweep = new();

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            var overdue = store.Invoices.Count(i => i.DueAt < DateTime.UtcNow && i.PaidAt == null);
            Console.WriteLine($"   [OverdueInvoiceSweep] {overdue} overdue invoices");
            FirstSweep.TrySetResult();
        } while (await timer.WaitForNextTickAsync(ct));
    }
}

public interface IExchangeRateClient
{
    Task<decimal> GetRateAsync(string currency, CancellationToken ct);
}

// layer: Infrastructure
public class ExchangeRateClient(HttpClient http) : IExchangeRateClient
{
    public async Task<decimal> GetRateAsync(string currency, CancellationToken ct)
    {
        var dto = await http.GetFromJsonAsync<RateResponse>($"rates/{currency}", ct);
        return dto!.Rate;
    }

    private sealed record RateResponse(string Currency, decimal Rate);
}

public class RateApiThatNeverAnswers : HttpMessageHandler
{
    private int calls;
    public int Calls => calls;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Interlocked.Increment(ref calls);
        await Task.Delay(TimeSpan.FromMinutes(10), ct);   // never answers in time
        return new HttpResponseMessage(System.Net.HttpStatusCode.OK);
    }
}
