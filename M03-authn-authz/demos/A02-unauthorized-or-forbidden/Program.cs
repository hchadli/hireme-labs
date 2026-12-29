// A02 - 401 or 403? A real API, six callers, and what each one receives.
// Run: dotnet run
// The program starts a small API on http://localhost:5310, then calls it with six different tokens.

using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Spectre.Console;

Console.OutputEncoding = Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 120;   // output sent to a file: long lines are not cut

const string Url = "http://localhost:5310";
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("a-demo-key-that-is-long-enough-32b!")) { KeyId = "key-1" };
var otherKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("ANOTHER-key-that-the-API-does-not-know!")) { KeyId = "key-1" };

// ---------------- the API ----------------
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(Url);
builder.Logging.SetMinimumLevel(LogLevel.Critical);   // a quiet console

builder.Services.AddAuthentication().AddJwtBearer(options =>
{
    options.MapInboundClaims = false;                      // keep the claim names exactly as they are in the token
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = "https://login.hireme.test",         // 1. made by the provider we trust?
        ValidAudience = "hireme-api",                      // 2. made for THIS api?
        IssuerSigningKey = key,                            // 3. really signed by that provider?
        RoleClaimType = "roles",
        ClockSkew = TimeSpan.Zero,
    };
});
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseAuthentication();    // WHO are you?  -> 401 when the answer is "I cannot tell"
app.UseAuthorization();     // MAY you?      -> 403 when the answer is "no"

app.MapGet("/health", () => "Healthy");                                                    // open to everybody
app.MapGet("/v1/missions", () => new[] { "Logo redesign", "Booking website" })
   .RequireAuthorization();                                                                // any signed-in caller
app.MapDelete("/v1/missions/{id:int}", (int id) => Results.NoContent())
   .RequireAuthorization(policy => policy.RequireRole("Admin"));                           // admins only

await app.StartAsync();

// ---------------- the six callers ----------------
DateTime now = DateTime.UtcNow;
string valid = Token(key, "hireme-api", now.AddHours(1), "Client");
string expired = Token(key, "hireme-api", now.AddHours(-1), "Client");
string otherApi = Token(key, "another-api", now.AddHours(1), "Client");
string forged = Token(otherKey, "hireme-api", now.AddHours(1), "Admin");
string admin = Token(key, "hireme-api", now.AddHours(1), "Admin");

Title("The two questions an API asks, in this order");
AnsiConsole.MarkupLine("   request ──► [yellow]1. WHO are you?[/] (authentication) ──► [yellow]2. MAY you do this?[/] (authorization) ──► the endpoint");
AnsiConsole.MarkupLine("               [red]401 Unauthorized[/]: I cannot tell     [red]403 Forbidden[/]: I know you, and it is no");

var table = new Table().Border(TableBorder.Rounded)
    .AddColumn("The caller sends").AddColumn("Request").AddColumn("Status").AddColumn("Header WWW-Authenticate");

using var client = new HttpClient();
await Call("no token", null, HttpMethod.Get, "/health");
await Call("no token", null, HttpMethod.Get, "/v1/missions");
await Call("an expired token", expired, HttpMethod.Get, "/v1/missions");
await Call("a token made for another API", otherApi, HttpMethod.Get, "/v1/missions");
await Call("a token signed with another key", forged, HttpMethod.Get, "/v1/missions");
await Call("a valid token, role Client", valid, HttpMethod.Get, "/v1/missions");
await Call("a valid token, role Client", valid, HttpMethod.Delete, "/v1/missions/1");
await Call("a valid token, role Admin", admin, HttpMethod.Delete, "/v1/missions/1");

Title("Six callers, one API");
AnsiConsole.Write(new Padder(table, new Padding(3, 0, 0, 0)));
AnsiConsole.MarkupLine("   [bold]401[/]: come back with a (better) token.   [bold]403[/]: a new token will not help, you lack the right.");

await app.StopAsync();

async Task Call(string who, string? token, HttpMethod method, string path)
{
    var request = new HttpRequestMessage(method, Url + path);
    if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

    HttpResponseMessage response = await client.SendAsync(request);
    int status = (int)response.StatusCode;
    string color = status < 300 ? "green" : "red";
    string header = response.Headers.WwwAuthenticate.ToString();
    int date = header.IndexOf(" at '");                      // drop the date, so that the output never changes
    if (date > 0) header = header[..date] + "\"";

    header = header.Replace("Bearer error=\"invalid_token\", error_description=", "invalid_token: ");

    table.AddRow(who, $"{method} {path}", $"[bold {color}]{status} {response.StatusCode}[/]", "[grey]" + Markup.Escape(header) + "[/]");
}

static string Token(SecurityKey signingKey, string audience, DateTime expires, string role) =>
    new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = "https://login.hireme.test",
        Audience = audience,
        NotBefore = expires.AddHours(-2),
        Expires = expires,
        Subject = new ClaimsIdentity([new Claim("sub", "clara-42"), new Claim("roles", role)]),
        SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256),
    });

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}
