// Demo D09: .Result holds a thread while it waits; await gives it back.
// The program starts the same API twice and sends the requests itself: one alone, then 50 at once,
// then 50 that give up after 100 ms. The exchange-rate call takes 500 ms each time.
// Timings depend on the machine: compare the two versions, not the exact numbers.
using System.Diagnostics;
using Spectre.Console;

await Run("VERSION 1: .Result blocks a thread while it waits", blocking: true);
await Run("VERSION 2: await gives the thread back", blocking: false);

async Task Run(string title, bool blocking)
{
    var builder = WebApplication.CreateBuilder();
    builder.WebHost.UseUrls("http://127.0.0.1:0");
    builder.Logging.ClearProviders();
    builder.Services.AddSingleton<SlowExchangeRateClient>();
    builder.Services.AddSingleton<IExchangeRateClient>(s => s.GetRequiredService<SlowExchangeRateClient>());
    var app = builder.Build();

    if (blocking)
    {
        // ── On the slide: layer: API endpoint ──
        app.MapPost("/v1/missions/{id}/publish", (int id, IExchangeRateClient rates) =>
        {
            decimal rate = rates.GetRateAsync("USD", CancellationToken.None).Result;
            return Results.Ok(new { id, rate });
        });
    }
    else
    {
        // ── On the slide: layer: API endpoint ──
        app.MapPost("/v1/missions/{id}/publish",
            async (int id, IExchangeRateClient rates, CancellationToken ct) =>   // ← async, ct
        {
            decimal rate = await rates.GetRateAsync("USD", ct);                  // ← await, token
            return Results.Ok(new { id, rate });
        });
    }

    await app.StartAsync();
    using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
    var rateClient = app.Services.GetRequiredService<SlowExchangeRateClient>();

    AnsiConsole.Write(new Rule($"[bold]{title}[/]").LeftJustified());
    await http.PostAsync("/v1/missions/42/publish", null);            // warm-up, not measured

    await Burst(http, 1);
    await Burst(http, 50);

    // 50 callers close the tab after 100 ms. How many rate calls does the server finish anyway?
    rateClient.Finished = 0;
    using (var gone = new CancellationTokenSource(TimeSpan.FromMilliseconds(100)))
    {
        var abandoned = Enumerable.Range(0, 50).Select(async _ =>
        {
            try { await http.PostAsync("/v1/missions/42/publish", null, gone.Token); }
            catch (OperationCanceledException) { }
        });
        await Task.WhenAll(abandoned);
    }
    await Task.Delay(4000);                                           // let the server finish what it started
    var colour = rateClient.Finished == 0 ? "green" : "red";
    AnsiConsole.MarkupLine("   50 callers give up after 100 ms");
    AnsiConsole.MarkupLine($"   rate calls the server finished anyway: [bold {colour}]{rateClient.Finished}[/]");
    AnsiConsole.WriteLine();

    await app.StopAsync();
}

static async Task Burst(HttpClient http, int callers)
{
    var total = Stopwatch.StartNew();
    var calls = Enumerable.Range(0, callers).Select(async _ =>
    {
        var one = Stopwatch.StartNew();
        var response = await http.PostAsync("/v1/missions/42/publish", null);
        return (Ok: response.IsSuccessStatusCode, Ms: one.ElapsedMilliseconds);
    });
    var results = await Task.WhenAll(calls);
    var times = results.Select(r => r.Ms).Order().ToArray();
    var slow = times[^1] > 1000 ? "red" : "green";

    AnsiConsole.MarkupLine($"   POST /v1/missions/42/publish x {callers} concurrent");
    AnsiConsole.MarkupLine($"   ok {results.Count(r => r.Ok)}/{callers}  fastest {times[0]} ms  median {times[times.Length / 2]} ms  " +
                           $"[bold {slow}]slowest {times[^1]} ms[/]  total {total.ElapsedMilliseconds} ms");
}

public interface IExchangeRateClient
{
    Task<decimal> GetRateAsync(string currency, CancellationToken ct);
}

/// <summary>Stands for a remote exchange-rate API that takes 500 ms to answer.</summary>
public class SlowExchangeRateClient : IExchangeRateClient
{
    public int Finished;

    public async Task<decimal> GetRateAsync(string currency, CancellationToken ct)
    {
        await Task.Delay(500, ct);
        Interlocked.Increment(ref Finished);
        return 1.0842m;
    }
}
