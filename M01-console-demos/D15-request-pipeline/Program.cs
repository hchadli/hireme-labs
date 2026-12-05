// Demo D15: a request crosses layers on the way in, and the response crosses them again on the way out.
// The four layers are those of the picture, each in its own colour. Each one writes a line when the
// request enters and when the response leaves. The program starts the API and sends four requests itself.
using Spectre.Console;

var builder = WebApplication.CreateBuilder();
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Logging.ClearProviders();
var app = builder.Build();

// 1. Error handling: the outermost layer. It catches what the inner layers throw.
app.Use(async (context, next) =>
{
    AnsiConsole.MarkupLine("   [blue]--> 1. error handling[/]");
    try
    {
        await next(context);
    }
    catch (Exception ex)
    {
        AnsiConsole.MarkupLine($"   [red]    1. caught {ex.GetType().Name}: it becomes a 500[/]");
        context.Response.StatusCode = 500;
    }
    AnsiConsole.MarkupLine($"   [blue]<-- 1. error handling[/]            [grey](response: {context.Response.StatusCode})[/]");
});

// 2. Identity check: who are you?
app.Use(async (context, next) =>
{
    AnsiConsole.MarkupLine("     [aqua]--> 2. identity check[/]");
    if (!context.Request.Headers.ContainsKey("X-User"))
    {
        AnsiConsole.MarkupLine("     [red]    2. nobody: 401, the request turns back here[/]");
        context.Response.StatusCode = 401;
        return;                                  // never calls next
    }
    await next(context);
    AnsiConsole.MarkupLine("     [aqua]<-- 2. back through the identity layer: nothing is checked again[/]");
});

// 3. Access check: are you allowed?
app.Use(async (context, next) =>
{
    AnsiConsole.MarkupLine("       [darkorange]--> 3. access check[/]");
    if (context.Request.Headers["X-User"] != "client")
    {
        AnsiConsole.MarkupLine("       [red]    3. not a client: 403, the request turns back here[/]");
        context.Response.StatusCode = 403;
        return;                                  // never calls next
    }
    await next(context);
    AnsiConsole.MarkupLine("       [darkorange]<-- 3. back through the access layer: nothing is checked again[/]");
});

// Your endpoint: the innermost box.
app.MapPost("/v1/missions", (bool crash = false) =>
{
    AnsiConsole.MarkupLine("         [bold green]* your endpoint: POST /v1/missions[/]");
    if (crash) throw new InvalidOperationException("a bug in the endpoint");
    return Results.Created("/v1/missions/1", new { id = 1 });
});

await app.StartAsync();
using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

await Send("1. a client, allowed", "/v1/missions", user: "client");
await Send("2. nobody (no identity)", "/v1/missions", user: null);
await Send("3. a freelancer (known, but not allowed)", "/v1/missions", user: "freelancer");
await Send("4. a client, and the endpoint has a bug", "/v1/missions?crash=true", user: "client");

await app.StopAsync();

async Task Send(string title, string path, string? user)
{
    AnsiConsole.Write(new Rule($"[bold]{title}[/]").LeftJustified());
    using var request = new HttpRequestMessage(HttpMethod.Post, path);
    if (user is not null) request.Headers.Add("X-User", user);
    var response = await http.SendAsync(request);
    var colour = response.IsSuccessStatusCode ? "green" : "red";
    AnsiConsole.MarkupLine($"   the caller receives: [bold {colour}]HTTP/1.1 {(int)response.StatusCode} {response.ReasonPhrase}[/]");
    AnsiConsole.WriteLine();
}
