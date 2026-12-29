// Demo D16: the order of the lines in Program.cs decides who gets an answer.
// The story: Azure calls GET /health every few seconds, WITHOUT an API key, to know if the API is alive.
// The program starts the same API twice. The only difference is which line comes first.
// For every request you see the layers it reaches, in order, and where it stops.
using Spectre.Console;

Mission[] missions =
[
    new(1, "Build a booking website", 4500m),
    new(2, "Migrate invoices to Azure SQL", 8000m),
];

await Run("VERSION A (the bug): the API key check is the FIRST line", healthProbeFirst: false);
await Run("VERSION B (the slide): the health probe is moved UP, above the key check", healthProbeFirst: true);

AnsiConsole.MarkupLine("[bold]Rule:[/] the top of Program.cs is the outer layer. ");
AnsiConsole.MarkupLine("A request meets the lines from top to bottom.");

async Task Run(string title, bool healthProbeFirst)
{
    var builder = WebApplication.CreateBuilder();
    builder.WebHost.UseUrls("http://127.0.0.1:0");
    builder.Logging.ClearProviders();
    builder.Services.AddHealthChecks();
    var app = builder.Build();

    if (healthProbeFirst) AddHealthProbe(app);       // health probe  // <- moved up
    AddApiKeyCheck(app);                             // require an API key
    if (!healthProbeFirst) AddHealthProbe(app);      // health probe

    app.MapGet("/v1/missions", () =>
    {
        AnsiConsole.MarkupLine("      [green]reaches the endpoint /v1/missions: answers 200[/]");
        return missions;
    });

    await app.StartAsync();
    using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

    AnsiConsole.Write(new Rule($"[bold]{title}[/]").LeftJustified());
    AnsiConsole.MarkupLine(healthProbeFirst
        ? "   Program.cs, top to bottom:  [aqua]1. health probe[/]   [darkorange]2. API key check[/]   [green]3. endpoints[/]"
        : "   Program.cs, top to bottom:  [darkorange]1. API key check[/]   [aqua]2. health probe[/]   [green]3. endpoints[/]");
    AnsiConsole.WriteLine();

    await Send(http, "Azure asks \"are you alive?\"", "/health", apiKey: false,
        good: 200, verdict: healthProbeFirst
            ? "Azure sees a healthy API."
            : "Azure thinks the API is dead, and keeps restarting it.");
    await Send(http, "A visitor without a key", "/v1/missions", apiKey: false,
        good: 401, verdict: "Refused, as wanted.");
    await Send(http, "You, with your key", "/v1/missions", apiKey: true,
        good: 200, verdict: "Works: this is why you never see the bug when you test.");

    await app.StopAsync();
}

// The health probe layer. UseHealthChecks answers /health itself and lets every other path through.
static void AddHealthProbe(WebApplication app)
{
    app.Use(async (context, next) =>
    {
        AnsiConsole.MarkupLine(context.Request.Path == "/health"
            ? "      [aqua]reaches the health probe: this is /health, it answers 200[/]"
            : "      [aqua]reaches the health probe: not /health, it lets it through[/]");
        await next(context);
    });
    app.UseHealthChecks("/health");
}

// The API key layer: no X-Api-Key header, no entry.
static void AddApiKeyCheck(WebApplication app)
{
    app.Use(async (context, next) =>
    {
        if (!context.Request.Headers.ContainsKey("X-Api-Key"))
        {
            AnsiConsole.MarkupLine("      [darkorange]reaches the API key check:[/] [red]no key, 401, it stops here[/]");
            context.Response.StatusCode = 401;
            return;                                  // short-circuit: never calls next
        }
        AnsiConsole.MarkupLine("      [darkorange]reaches the API key check: key present, it lets it through[/]");
        await next(context);
    });
}

static async Task Send(HttpClient http, string who, string path, bool apiKey, int good, string verdict)
{
    AnsiConsole.MarkupLine($"   [bold]{who}[/]: GET {path}{(apiKey ? " + X-Api-Key" : ", no key")}");
    using var request = new HttpRequestMessage(HttpMethod.Get, path);
    if (apiKey) request.Headers.Add("X-Api-Key", "demo");
    var response = await http.SendAsync(request);
    var status = (int)response.StatusCode;
    var colour = status == good ? "green" : "red";
    AnsiConsole.MarkupLine($"      [bold {colour}]HTTP/1.1 {status} {response.ReasonPhrase}[/]");
    AnsiConsole.MarkupLine($"      [grey]{verdict}[/]");
    AnsiConsole.WriteLine();
}

record Mission(int Id, string TitleEn, decimal Budget);
