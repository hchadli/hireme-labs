// Demo D17: one route, one HTTP verb, one function.
// The program starts the API and sends four requests itself. For each one it says which function
// answered and where its values came from. The last four lines are the ones shown on the slide.
using System.Net.Http.Json;
using Spectre.Console;

var builder = WebApplication.CreateBuilder();
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Logging.ClearProviders();
var app = builder.Build();

// In-memory stand-in for the database: one mission, number 7.
var store = new List<Mission> { new(7, "Website audit", 900m) };
var nextId = 8;
var functionThatRan = "";

// ── On the slide ────────────────────────────────────────────────────────────────────────────
var missions = app.MapGroup("/v1/missions");                  // the prefix, written once

missions.MapGet("/{id:int}", (int id) =>                      // GET /v1/missions/7
{
    functionThatRan = $"MapGet(\"/{{id:int}}\") ran, with id = {id} taken from the URL";
    var mission = store.Find(m => m.Id == id);
    return mission is null ? Results.NotFound() : Results.Ok(mission);
});

missions.MapPost("/", (CreateMissionRequest request) =>       // POST /v1/missions + JSON
{
    functionThatRan = $"MapPost(\"/\") ran, with request built from the JSON body";
    var mission = new Mission(nextId++, request.TitleEn, request.Budget);
    store.Add(mission);
    return Results.Created($"/v1/missions/{mission.Id}", mission);
});
// ────────────────────────────────────────────────────────────────────────────────────────

await app.StartAsync();
using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };
var summary = new List<string>();

await Send("GET ", "/v1/missions/7", null, "id = 7, from the URL");
await Send("GET ", "/v1/missions/999", null, "the route matches, no mission 999");
await Send("GET ", "/v1/missions/abc", null, "\"abc\" is not an int: no route matches");
await Send("POST", "/v1/missions", new CreateMissionRequest("Logo redesign", 1200m), "Location: /v1/missions/8");

await app.StopAsync();

AnsiConsole.Write(new Rule("[bold]Summary (the four lines of the slide)[/]").LeftJustified());
foreach (var line in summary) AnsiConsole.WriteLine(line);

async Task Send(string verb, string path, CreateMissionRequest? body, string why)
{
    functionThatRan = "";
    AnsiConsole.Write(new Rule($"[bold]{verb.Trim()} {path}[/]").LeftJustified());
    if (body is not null)
        AnsiConsole.MarkupLineInterpolated($"   body sent : [grey]{{\"titleEn\":\"{body.TitleEn}\",\"budget\":{body.Budget}}}[/]");

    var response = body is null ? await http.GetAsync(path) : await http.PostAsJsonAsync(path, body);

    if (functionThatRan == "")
        AnsiConsole.MarkupLine("   function  : [red]none. No route matches this address, so no function of yours ran.[/]");
    else
        AnsiConsole.MarkupLineInterpolated($"   function  : [aqua]{functionThatRan}[/]");

    var status = $"{(int)response.StatusCode} {response.ReasonPhrase}";
    var colour = response.IsSuccessStatusCode ? "green" : "darkorange";
    AnsiConsole.MarkupLine($"   answer    : [bold {colour}]HTTP/1.1 {status}[/]");
    if (response.Headers.Location is { } location)
        AnsiConsole.MarkupLineInterpolated($"   Location  : {location}");
    var text = await response.Content.ReadAsStringAsync();
    if (text.Length > 0) AnsiConsole.MarkupLineInterpolated($"   body      : [grey]{text}[/]");
    AnsiConsole.WriteLine();

    summary.Add($"{verb} {path,-18} {status,-15} {why}");
}

public record CreateMissionRequest(string TitleEn, decimal Budget);
public record Mission(int Id, string TitleEn, decimal Budget);
