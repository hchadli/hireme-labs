// A04 - Ownership: "a client changes only THEIR OWN missions".
//       A role cannot say that. The handler compares the owner of the mission with the caller.
// Run: dotnet run
// The program starts a small API on http://localhost:5330, then calls it as three different users.

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Spectre.Console;

Console.OutputEncoding = Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 120;   // output sent to a file: long lines are not cut

const string Url = "http://localhost:5330";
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
builder.Services.AddAuthorization();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();        // "who is calling?", for the use cases
builder.Services.AddSingleton(new List<Mission>
{
    new() { Id = 1, Title = "Booking website", Budget = 4500m, OwnerId = "clara" },
    new() { Id = 2, Title = "Logo redesign", Budget = 1200m, OwnerId = "karim" },
});
builder.Services.AddScoped<ChangeBudgetHandler>();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

app.MapPut("/v1/missions/{id:int}/budget", (int id, ChangeBudget body, ChangeBudgetHandler handler) =>
    handler.Handle(id, body.Budget) switch
    {
        ChangeBudgetResult.Changed => Results.NoContent(),
        ChangeBudgetResult.NotFound => Results.NotFound(),
        _ => Results.Forbid(),                                   // 403: we know you, and this mission is not yours
    })
   .RequireAuthorization(policy => policy.RequireRole("Client", "Admin"));

await app.StartAsync();

// ---------------- the picture ----------------
Title("What a role can say, and what it cannot");
AnsiConsole.MarkupLine("   the role says : \"Clara is a [blue]Client[/]\"                       ──► checked by a policy, before the endpoint");
AnsiConsole.MarkupLine("   the rule says : \"a client changes only [yellow]THEIR OWN[/] missions\"   ──► needs the mission: checked in the handler");
var missions = new Table().Border(TableBorder.Rounded)
    .AddColumn("Mission").AddColumn("Title").AddColumn("Owner (the 'sub' of the token that created it)")
    .AddRow("1", "Booking website", "[yellow]clara[/]")
    .AddRow("2", "Logo redesign", "[yellow]karim[/]");
AnsiConsole.Write(new Padder(missions, new Padding(3, 0, 0, 0)));

// ---------------- the callers ----------------
string clara = Token("clara", "Client");
string karim = Token("karim", "Client");
string sofia = Token("sofia", "Admin");
string lucas = Token("lucas", "Freelancer");

var results = new Table().Border(TableBorder.Rounded)
    .AddColumn("Caller").AddColumn("Request").AddColumn("Status").AddColumn("Why");
using var client = new HttpClient();
await Call("clara, Client", clara, 1, "the mission is hers");
await Call("karim, Client", karim, 1, "he IS a client, but the mission is Clara's");
await Call("sofia, Admin", sofia, 1, "an admin may change any mission");
await Call("lucas, Freelancer", lucas, 1, "stopped by the role, before the handler");
await Call("clara, Client", clara, 99, "there is no mission 99");

Title("Who may change the budget of a mission?");
AnsiConsole.Write(new Padder(results, new Padding(3, 0, 0, 0)));
AnsiConsole.MarkupLine("   [bold]The id of the caller comes from the TOKEN, never from the request: a body can lie, a signed token cannot.[/]");

await app.StopAsync();

async Task Call(string who, string token, int missionId, string why)
{
    var request = new HttpRequestMessage(HttpMethod.Put, $"{Url}/v1/missions/{missionId}/budget")
    {
        Content = JsonContent.Create(new ChangeBudget(5000m)),
    };
    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    HttpResponseMessage response = await client.SendAsync(request);
    int status = (int)response.StatusCode;
    string color = status < 300 ? "green" : "red";
    results.AddRow(who, $"PUT /v1/missions/{missionId}/budget", $"[bold {color}]{status} {response.StatusCode}[/]", why);
}

string Token(string id, string role) =>
    new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = "https://login.hireme.test",
        Audience = "hireme-api",
        Expires = DateTime.UtcNow.AddHours(1),
        Subject = new ClaimsIdentity([new Claim("sub", id), new Claim("roles", role)]),
        SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
    });

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

public record ChangeBudget(decimal Budget);

public class Mission
{
    public int Id { get; init; }
    public string Title { get; init; } = "";
    public decimal Budget { get; set; }
    public string OwnerId { get; init; } = "";
}

// ---------- Application layer: it does not know HTTP, it only asks "who is calling?" ----------
public interface ICurrentUser
{
    string Id { get; }
    bool IsAdmin { get; }
}

public enum ChangeBudgetResult { Changed, NotFound, NotYours }

public class ChangeBudgetHandler(List<Mission> missions, ICurrentUser currentUser)
{
    public ChangeBudgetResult Handle(int missionId, decimal budget)
    {
        Mission? mission = missions.FirstOrDefault(m => m.Id == missionId);
        if (mission is null) return ChangeBudgetResult.NotFound;

        bool isOwner = mission.OwnerId == currentUser.Id;
        if (!isOwner && !currentUser.IsAdmin) return ChangeBudgetResult.NotYours;

        mission.Budget = budget;
        return ChangeBudgetResult.Changed;
    }
}

// ---------- Api layer: it reads the token of the current request ----------
public class CurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    public string Id => http.HttpContext!.User.FindFirst("sub")!.Value;
    public bool IsAdmin => http.HttpContext!.User.IsInRole("Admin");
}
