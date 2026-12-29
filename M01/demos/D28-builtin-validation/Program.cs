// Demo D28: two ways to validate a request, and how to choose.
// Built-in validation (.NET 10): attributes on the request, one line in Program.cs, no code in the endpoint.
// FluentValidation: a rule written in C#, for what an attribute cannot see.
// The test: "is one field enough to decide?" Yes: built-in. No: FluentValidation.
// The program starts the API and sends the requests itself.
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Json;
using FluentValidation;
using Spectre.Console;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Logging.ClearProviders();
builder.Services.AddProblemDetails();

// ── On the slide: one line switches the built-in validation on, for every endpoint ──
builder.Services.AddValidation();

builder.Services.AddScoped<IValidator<CreateMissionRequest>, CreateMissionValidator>();

var app = builder.Build();
var missions = app.MapGroup("/v1/missions");

// Endpoint A: no validation code at all. The attributes on the request do the work.
missions.MapPost("/builtin", (CreateMissionRequest request) =>
    Results.Created("/v1/missions/1", request));

// Endpoint B: the same, plus a filter that asks the FluentValidation rule.
missions.MapPost("/both", (CreateMissionRequest request) =>
    Results.Created("/v1/missions/1", request))
    .AddEndpointFilter<ValidationFilter<CreateMissionRequest>>();

await app.StartAsync();
using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

AnsiConsole.Write(new Rule("[bold]1. A bad shape: an empty title and a budget of -50[/]").LeftJustified());
AnsiConsole.MarkupLine("   [grey]One field is enough to decide: the built-in validation answers.[/]");
await Post(http, "built-in validation", "/v1/missions/builtin", """{"titleEn":"","budget":-50,"urgent":false}""");

AnsiConsole.Write(new Rule("[bold]2. A business rule: an urgent mission at 200[/]").LeftJustified());
AnsiConsole.MarkupLine("   [grey]The rule needs two fields (urgent AND budget): an attribute cannot see it.[/]");
await Post(http, "built-in validation alone", "/v1/missions/builtin", """{"titleEn":"Logo redesign","budget":200,"urgent":true}""");
await Post(http, "built-in + FluentValidation", "/v1/missions/both", """{"titleEn":"Logo redesign","budget":200,"urgent":true}""");

AnsiConsole.Write(new Rule("[bold]3. A valid request: an urgent mission at 1200[/]").LeftJustified());
await Post(http, "built-in + FluentValidation", "/v1/missions/both", """{"titleEn":"Logo redesign","budget":1200,"urgent":true}""");

await app.StopAsync();

static async Task Post(HttpClient http, string who, string path, string json)
{
    var response = await http.PostAsync(path, new StringContent(json, Encoding.UTF8, "application/json"));
    var body = await response.Content.ReadAsStringAsync();
    var status = (int)response.StatusCode;
    var colour = status < 300 ? "green" : "darkorange";

    AnsiConsole.MarkupLineInterpolated($"   {who,-28}: [bold {colour}]HTTP/1.1 {status} {response.ReasonPhrase}[/]");
    if (status == 400)
    {
        // Show only what a caller reads: the errors, field by field.
        using var document = JsonDocument.Parse(body);
        foreach (var field in document.RootElement.GetProperty("errors").EnumerateObject())
            AnsiConsole.MarkupLineInterpolated($"      [darkorange]{field.Name}: {field.Value[0].GetString()}[/]");
    }
}

// ── On the slide: the shape of the request, said with attributes. One field at a time. ──
public record CreateMissionRequest(
    [Required, StringLength(100)] string TitleEn,
    [Range(1, 1_000_000)] decimal Budget,
    bool Urgent);

// ── On the slide: a business rule. It looks at two fields, so it is written in C#. ──
public class CreateMissionValidator : AbstractValidator<CreateMissionRequest>
{
    public CreateMissionValidator() =>
        RuleFor(m => m.Budget).GreaterThan(500)
            .When(m => m.Urgent)
            .WithMessage("An urgent mission costs more than 500.");
}

/// <summary>One filter, written once, asks the FluentValidation rule of any request type that has one.</summary>
public class ValidationFilter<T>(IValidator<T> validator) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<T>().First();
        var result = await validator.ValidateAsync(request);
        return result.IsValid ? await next(context) : Results.ValidationProblem(result.ToDictionary());
    }
}
