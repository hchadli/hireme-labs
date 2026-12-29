// A03 - Roles, scopes and policies: who may do what on the missions.
// Run: dotnet run
// The program starts a small API on http://localhost:5320, then calls it as six different callers.

using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Spectre.Console;

Console.OutputEncoding = Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 120;   // output sent to a file: long lines are not cut

const string Url = "http://localhost:5320";
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("a-demo-key-that-is-long-enough-32b!")) { KeyId = "key-1" };

// ---------------- the API ----------------
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(Url);
builder.Logging.SetMinimumLevel(LogLevel.Critical);

builder.Services.AddAuthentication().AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = "https://login.hireme.test",
        ValidAudience = "hireme-api",
        IssuerSigningKey = key,
        RoleClaimType = "roles",
    };
});

// The rules, each with a NAME, all in one place.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())   // closed by default
    .AddPolicy("CanReadMissions", policy => policy.RequireAssertion(context =>
        context.User.HasScope("Missions.Read") || context.User.IsInRole("Missions.Read.All")))
    .AddPolicy("CanPublishMissions", policy => policy
        .RequireRole("Client")                                                        // the USER is a client...
        .RequireAssertion(context => context.User.HasScope("Missions.Write")))        // ...and the APP may write
    .AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => "Healthy").AllowAnonymous();                       // the only open door
app.MapGet("/v1/me", (ClaimsPrincipal user) => user.FindFirst("name")?.Value); // no rule written: the default applies
app.MapGet("/v1/missions", () => new[] { "Logo redesign" }).RequireAuthorization("CanReadMissions");
app.MapPost("/v1/missions", () => Results.Created()).RequireAuthorization("CanPublishMissions");
app.MapDelete("/v1/missions/{id:int}", (int id) => Results.NoContent()).RequireAuthorization("AdminOnly");

await app.StartAsync();

// ---------------- the picture ----------------
Title("Three words, three questions");
var words = new Table().Border(TableBorder.Rounded)
    .AddColumn("Word").AddColumn("The question").AddColumn("In the token").AddColumn("Example")
    .AddRow("[blue]Role[/]", "what IS the user?", "roles", "Client, Freelancer, Admin")
    .AddRow("[green]Scope[/]", "what may the APP do for the user?", "scp", "Missions.Read, Missions.Write")
    .AddRow("[yellow]Application permission[/]", "what may a program do with NO user?", "roles", "Missions.Read.All")
    .AddRow("[bold]Policy[/]", "the rule of the API, with a name", "(in the code)", "CanPublishMissions = Client + Missions.Write");
AnsiConsole.Write(new Padder(words, new Padding(3, 0, 0, 0)));

// ---------------- the six callers ----------------
(string Who, string? Token)[] callers =
[
    ("nobody (no token)", null),
    ("Clara, [blue]Client[/], app with [green]Read + Write[/]", Token("Clara", roles: ["Client"], scopes: "Missions.Read Missions.Write")),
    ("Clara, [blue]Client[/], app with [green]Read[/] only", Token("Clara", roles: ["Client"], scopes: "Missions.Read")),
    ("Lucas, [blue]Freelancer[/], app with [green]Read + Write[/]", Token("Lucas", roles: ["Freelancer"], scopes: "Missions.Read Missions.Write")),
    ("Sofia, [blue]Admin[/], app with [green]Read + Write[/]", Token("Sofia", roles: ["Admin"], scopes: "Missions.Read Missions.Write")),
    ("the nightly job, no user, [yellow]Missions.Read.All[/]", Token("nightly-job", roles: ["Missions.Read.All"], scopes: null)),
];

var matrix = new Table().Border(TableBorder.Rounded)
    .AddColumn("Caller").AddColumn("GET /health").AddColumn("GET /v1/me").AddColumn("GET /v1/missions").AddColumn("POST /v1/missions").AddColumn("DELETE /v1/missions/1");
matrix.AddRow("[grey]the rule[/]", "[grey]open[/]", "[grey]signed in[/]", "[grey]CanReadMissions[/]", "[grey]CanPublishMissions[/]", "[grey]AdminOnly[/]");

using var client = new HttpClient();
foreach (var (who, token) in callers)
{
    matrix.AddRow(who,
        await Call(HttpMethod.Get, "/health", token),
        await Call(HttpMethod.Get, "/v1/me", token),
        await Call(HttpMethod.Get, "/v1/missions", token),
        await Call(HttpMethod.Post, "/v1/missions", token),
        await Call(HttpMethod.Delete, "/v1/missions/1", token));
}

Title("Six callers, five endpoints");
AnsiConsole.Write(new Padder(matrix, new Padding(3, 0, 0, 0)));
AnsiConsole.MarkupLine("   Line 3: Clara IS a client, but this app may only read: [red]403[/]. The role and the scope are both needed.");
AnsiConsole.MarkupLine("   Line 4: the app may write, but Lucas is not a client: [red]403[/].");
AnsiConsole.MarkupLine("   Last line: no user at all. The job gets what its own permission allows, nothing more.");

await app.StopAsync();

async Task<string> Call(HttpMethod method, string path, string? token)
{
    var request = new HttpRequestMessage(method, Url + path);
    if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    int status = (int)(await client.SendAsync(request)).StatusCode;
    return status < 300 ? $"[bold green]{status}[/]" : $"[bold red]{status}[/]";
}

string Token(string name, string[] roles, string? scopes)
{
    var claims = new List<Claim> { new("sub", name.ToLowerInvariant()), new("name", name) };
    claims.AddRange(roles.Select(role => new Claim("roles", role)));
    if (scopes is not null) claims.Add(new Claim("scp", scopes));

    return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = "https://login.hireme.test",
        Audience = "hireme-api",
        Expires = DateTime.UtcNow.AddHours(1),
        Subject = new ClaimsIdentity(claims),
        SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
    });
}

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

public static class ClaimsPrincipalExtensions
{
    // The scopes travel in ONE claim, separated by spaces: "Missions.Read Missions.Write".
    public static bool HasScope(this ClaimsPrincipal user, string scope) =>
        (user.FindFirst("scp")?.Value ?? "").Split(' ').Contains(scope);
}
