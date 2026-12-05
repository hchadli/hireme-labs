// Demo D19: three guards in front of the API. CORS for browsers, rate limiting for robots,
// the health check for Azure. The program starts the API and plays each visitor itself.
using Microsoft.AspNetCore.RateLimiting;
using Spectre.Console;

var builder = WebApplication.CreateBuilder();
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Logging.ClearProviders();

// ── The three guards, declared in Program.cs ────────────────────────────────────────────
// 1. CORS: only our own web site may call the API from a browser.
builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy =>
    policy.WithOrigins("https://hireme.example")));

// 2. Rate limiting: at most 3 searches per 10 seconds.
builder.Services.AddRateLimiter(limiter =>
{
    limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // The polite part of the solution: tell the caller WHEN it may come back.
    limiter.OnRejected = (context, _) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "10";
        return ValueTask.CompletedTask;
    };
    // One counter for everybody keeps the demo short. A real API counts per user or per IP address.
    limiter.AddFixedWindowLimiter("search", window =>
    {
        window.PermitLimit = 3;
        window.Window = TimeSpan.FromSeconds(10);
    });
});

// 3. Health check: an address that answers without any login.
builder.Services.AddHealthChecks();
// ────────────────────────────────────────────────────────────────────────────────────────

var app = builder.Build();
app.UseCors();
app.UseRateLimiter();
app.MapHealthChecks("/health");

string[] missions = ["Build a booking website", "Migrate invoices to Azure SQL"];
app.MapGet("/v1/missions", () => missions);
app.MapGet("/v1/missions/search", () => missions).RequireRateLimiting("search");

await app.StartAsync();
using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

// ── 1. CORS ──
AnsiConsole.Write(new Rule("[bold]1. CORS: which web sites may call the API from a browser[/]").LeftJustified());
await FromSite("https://hireme.example", "our own Angular site");
await FromSite("https://evil.example", "a site we do not know");
AnsiConsole.MarkupLine("   [bold]What this shows[/]");
AnsiConsole.MarkupLine("   - The API did not refuse the unknown site: it answered 200 and sent the data.");
AnsiConsole.MarkupLine("   - The only difference is one header. The [bold]browser[/] reads it and decides");
AnsiConsole.MarkupLine("     whether the page may see the answer. The check happens in the browser.");
AnsiConsole.MarkupLine("   - curl, Postman or a script are not browsers: they never look at that header");
AnsiConsole.MarkupLine("     and simply get the data.");
AnsiConsole.MarkupLine("   [bold]So:[/] CORS protects your users in their browser. It does not protect the API.");
AnsiConsole.WriteLine();

// ── 2. Rate limiting ──
AnsiConsole.Write(new Rule("[bold]2. Rate limiting: 3 searches per 10 seconds, a robot sends 5[/]").LeftJustified());
for (var i = 1; i <= 5; i++)
{
    var response = await http.GetAsync("/v1/missions/search");
    var status = (int)response.StatusCode;
    var colour = status == 200 ? "green" : "red";
    var note = status == 200 ? "served" : $"refused, Retry-After: {response.Headers.RetryAfter} seconds";
    AnsiConsole.MarkupLine($"   request {i}: [bold {colour}]HTTP/1.1 {status} {response.ReasonPhrase}[/]  [grey]{note}[/]");
}
AnsiConsole.MarkupLine("   [bold]The solution has two halves[/]");
AnsiConsole.MarkupLine("   - The API answers 429 and says when to come back (Retry-After header).");
AnsiConsole.MarkupLine("   - The caller waits that long, then tries again, instead of hammering.");
AnsiConsole.WriteLine();

// ── 3. Health check ──
AnsiConsole.Write(new Rule("[bold]3. Health check: Azure asks \"are you alive?\"[/]").LeftJustified());
var health = await http.GetAsync("/health");
AnsiConsole.MarkupLine($"   GET /health, no key, no login: [bold green]HTTP/1.1 {(int)health.StatusCode} {health.ReasonPhrase}[/], body: {await health.Content.ReadAsStringAsync()}");

await app.StopAsync();

async Task FromSite(string origin, string who)
{
    using var request = new HttpRequestMessage(HttpMethod.Get, "/v1/missions");
    request.Headers.Add("Origin", origin);     // a browser adds this header by itself
    var response = await http.SendAsync(request);
    var allowed = response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values);

    AnsiConsole.MarkupLineInterpolated($"   A page of [bold]{origin}[/] ({who})");
    AnsiConsole.MarkupLineInterpolated($"      answer : HTTP/1.1 {(int)response.StatusCode} {response.ReasonPhrase}");
    if (allowed)
    {
        AnsiConsole.MarkupLineInterpolated($"      header : [green]Access-Control-Allow-Origin: {values!.First()}[/]");
        AnsiConsole.MarkupLine("      [green]The browser gives the answer to the page.[/]");
    }
    else
    {
        AnsiConsole.MarkupLine("      header : [red]no Access-Control-Allow-Origin[/]");
        AnsiConsole.MarkupLine("      [red]The browser throws the answer away: the page gets an error.[/]");
    }
    AnsiConsole.WriteLine();
}
