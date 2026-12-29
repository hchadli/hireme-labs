// Demo D18: the same bad request, sent to three versions of the API.
// Version 1 trusts the budget: an empty 500.
// Version 2 asks a validator first: a 400 that says what to fix (the slide).
// Version 3 is the same, the way a real project does it: the validation is a filter, not code in the endpoint.
// All run in Production, like on Azure. The program starts each version and sends the requests itself.
using System.Text;
using System.Text.Json;
using FluentValidation;
using Spectre.Console;

const string BadRequest = """{"titleEn":"Logo redesign","budget":-50000}""";
const string GoodRequest = """{"titleEn":"Logo redesign","budget":1200}""";

await Run(1, "VERSION 1: the endpoint trusts what it receives");
await Run(2, "VERSION 2: the endpoint asks the validator first");
await Run(3, "VERSION 3 (best practice): a filter asks the validator");

AnsiConsole.Write(new Rule("[bold]The solution has three pieces[/]").LeftJustified());
AnsiConsole.MarkupLine("   1. the rule   : [aqua]RuleFor(m => m.Budget).GreaterThan(0)[/]");
AnsiConsole.MarkupLine("   2. the wiring : [aqua]AddScoped<IValidator<...>, CreateMissionValidator>()[/]");
AnsiConsole.MarkupLine("   3. the call   : [aqua]validator.ValidateAsync(request)[/], before anything else");

async Task Run(int version, string title)
{
    var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
    builder.WebHost.UseUrls("http://127.0.0.1:0");
    builder.Logging.ClearProviders();
    builder.Services.AddProblemDetails();

    // Piece 2, the wiring: "when someone asks for a validator of CreateMissionRequest, give this one".
    builder.Services.AddScoped<IValidator<CreateMissionRequest>, CreateMissionValidator>();

    var app = builder.Build();

    // Demo only: remembers the exception, then lets it go on its way.
    app.Use(async (context, next) =>
    {
        try { await next(context); }
        catch (Exception ex) { Trace.Say($"new Mission(...) throws {ex.GetType().Name}"); throw; }
    });

    var store = new List<Mission>();
    var nextId = 1;
    var missions = app.MapGroup("/v1/missions");

    if (version == 1)
    {
        // ── On the slide: the endpoint trusts what it receives ──
        missions.MapPost("/", (CreateMissionRequest request) =>
        {
            var mission = new Mission(nextId++, request.TitleEn, request.Budget);
            store.Add(mission);
            return Results.Created($"/v1/missions/{mission.Id}", mission);
        });
    }
    else if (version == 2)
    {
        // ── On the slide, piece 3: the endpoint asks the validator BEFORE doing anything ──
        missions.MapPost("/", async (CreateMissionRequest request,
            IValidator<CreateMissionRequest> validator) =>
        {
            var result = await validator.ValidateAsync(request);
            if (!result.IsValid)
            {
                Trace.Say("the validator refuses, the mission is never built");
                return Results.ValidationProblem(result.ToDictionary());   // ← 400, with the reason
            }

            Trace.Say("the validator accepts, the mission is built");
            var mission = new Mission(nextId++, request.TitleEn, request.Budget);
            store.Add(mission);
            return Results.Created($"/v1/missions/{mission.Id}", mission);
        });
    }
    else
    {
        // ── Best practice: the endpoint has no validation code. One line plugs the filter in. ──
        missions.MapPost("/", (CreateMissionRequest request) =>
        {
            Trace.Say("the endpoint runs: the filter let the request through");
            var mission = new Mission(nextId++, request.TitleEn, request.Budget);
            store.Add(mission);
            return Results.Created($"/v1/missions/{mission.Id}", mission);
        })
        .AddEndpointFilter<ValidationFilter<CreateMissionRequest>>();
    }

    await app.StartAsync();
    using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

    AnsiConsole.Write(new Rule($"[bold]{title}[/]").LeftJustified());
    await Post(http, "A budget of -50000 (a typo)", BadRequest, version == 1
        ? "The caller knows nothing. And 500 says: the server is broken."
        : "The caller knows which field is wrong, and why.");
    if (version > 1)
        await Post(http, "A budget of 1200", GoodRequest, "A valid request still works.");

    await app.StopAsync();
}

static async Task Post(HttpClient http, string what, string json, string verdict)
{
    Trace.Clear();
    AnsiConsole.MarkupLineInterpolated($"   [bold]{what}[/]");
    AnsiConsole.MarkupLineInterpolated($"      request  : POST /v1/missions  [grey]{json}[/]");
    var response = await http.PostAsync("/v1/missions", new StringContent(json, Encoding.UTF8, "application/json"));
    var body = await response.Content.ReadAsStringAsync();
    var status = (int)response.StatusCode;
    var colour = status switch { < 300 => "green", < 500 => "darkorange", _ => "red" };

    AnsiConsole.MarkupLineInterpolated($"      inside   : [aqua]{Trace.Last}[/]");
    AnsiConsole.MarkupLine($"      answer   : [bold {colour}]HTTP/1.1 {status} {response.ReasonPhrase}[/]");
    AnsiConsole.MarkupLineInterpolated($"      body     : {Encoding.UTF8.GetByteCount(body)} bytes, {response.Content.Headers.ContentType?.MediaType ?? "no content type"}");
    if (status == 400)
    {
        // Show only what a caller reads: the errors, field by field.
        using var document = JsonDocument.Parse(body);
        AnsiConsole.MarkupLineInterpolated($"      errors   : [darkorange]{document.RootElement.GetProperty("errors").GetRawText()}[/]");
    }
    AnsiConsole.MarkupLineInterpolated($"      [grey]{verdict}[/]");
    AnsiConsole.WriteLine();
}

// ── On the slide, piece 1: the rule ──
public class CreateMissionValidator : AbstractValidator<CreateMissionRequest>
{
    public CreateMissionValidator() => RuleFor(m => m.Budget).GreaterThan(0);
}

// ── Best practice: one filter, written once, validates any request type that has a validator ──
public class ValidationFilter<T>(IValidator<T> validator) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<T>().First();
        var result = await validator.ValidateAsync(request);
        if (!result.IsValid)
        {
            Trace.Say("the filter refuses, the endpoint never runs");
            return Results.ValidationProblem(result.ToDictionary());
        }
        return await next(context);
    }
}

public record CreateMissionRequest(string TitleEn, decimal Budget);

public class Mission
{
    public int Id { get; }
    public string TitleEn { get; }
    public decimal Budget { get; }

    public Mission(int id, string titleEn, decimal budget)
    {
        // Stands in for the database refusing the row
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(budget);
        Id = id;
        TitleEn = titleEn;
        Budget = budget;
    }
}

/// <summary>Demo only: remembers what happened inside the API during the last request.</summary>
public static class Trace
{
    public static string Last { get; private set; } = "";
    public static void Say(string what) => Last = what;
    public static void Clear() => Last = "";
}
