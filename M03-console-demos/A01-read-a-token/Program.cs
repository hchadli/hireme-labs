// A01 - What is inside a token (a JWT), and why nobody can change it.
// Run: dotnet run

using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Spectre.Console;

Console.OutputEncoding = Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

// The identity provider owns a secret key. Here we play its role.
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("a-demo-key-that-is-long-enough-32b!")) { KeyId = "key-1" };

string token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
{
    Issuer = "https://login.hireme.test",            // who made the token
    Audience = "hireme-api",                          // who it is for
    IssuedAt = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc),
    NotBefore = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc),
    Expires = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc),
    Subject = new ClaimsIdentity(
    [
        new Claim("sub", "clara-42"),                 // who the user is
        new Claim("name", "Clara Dubois"),
        new Claim("roles", "Client"),                 // what the user is
        new Claim("scp", "Missions.Read Missions.Write"),   // what the app may do for the user
    ]),
    SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
});

string[] parts = token.Split('.');

Title("1. A token is one line of text, in three parts separated by dots");
AnsiConsole.MarkupLine($"   [blue]{Shorten(parts[0])}[/].[green]{Shorten(parts[1])}[/].[red]{Shorten(parts[2])}[/]");
AnsiConsole.MarkupLine($"   [grey]({token.Length} characters; shortened here)[/]");
AnsiConsole.MarkupLine("   [blue]header[/] . [green]payload[/] . [red]signature[/]");

Title("2. The header and the payload are NOT secret: anyone can read them");
AnsiConsole.MarkupLine("   [blue]header[/]   " + Markup.Escape(Decode(parts[0])));
AnsiConsole.MarkupLine("   [green]payload:[/]");
var claims = new Table().Border(TableBorder.Rounded).AddColumn("Claim").AddColumn("Value").AddColumn("What it says");
using (JsonDocument payload = JsonDocument.Parse(Decode(parts[1])))
{
    foreach (var claim in payload.RootElement.EnumerateObject())
        claims.AddRow($"[green]{claim.Name}[/]", Markup.Escape(claim.Value.ToString()), Meaning(claim.Name));
}
AnsiConsole.Write(new Padder(claims, new Padding(3, 0, 0, 0)));
AnsiConsole.MarkupLine("   [yellow]So: never put a password or a secret in a token.[/]");

Title("3. The signature: the API checks that nothing was changed");
var rules = new TokenValidationParameters
{
    ValidIssuer = "https://login.hireme.test",
    ValidAudience = "hireme-api",
    IssuerSigningKey = key,
    ValidateLifetime = false,       // the demo token has fixed dates, so that the output never changes
};
var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, rules);
AnsiConsole.MarkupLine($"   the original token                    : {(result.IsValid ? "[bold green]accepted[/]" : "[bold red]refused[/]")}");

// A cheater edits the payload: Client becomes Admin. The signature no longer matches.
string forgedPayload = Base64UrlEncoder.Encode(Decode(parts[1]).Replace("\"Client\"", "\"Admin\""));
string forged = $"{parts[0]}.{forgedPayload}.{parts[2]}";
result = await new JsonWebTokenHandler().ValidateTokenAsync(forged, rules);
AnsiConsole.MarkupLine($"   the same token, 'Client' -> 'Admin'   : {(result.IsValid ? "[bold green]accepted[/]" : "[bold red]refused[/]")}   [grey]{result.Exception?.GetType().Name}[/]");
AnsiConsole.MarkupLine("   [bold]Readable by everyone, changeable by nobody: only the identity provider has the key that signs.[/]");

static string Decode(string part) => Base64UrlEncoder.Decode(part);

static string Shorten(string text) => text[..14] + "..." + text[^6..];

static string Meaning(string claim) => claim switch
{
    "iss" => "issuer: who made the token",
    "aud" => "audience: the API it is for",
    "sub" => "subject: the id of the user",
    "name" => "a name to display",
    "roles" => "what the user IS",
    "scp" => "scopes: what the APP may do for the user",
    "iat" => "issued at (seconds since 1970)",
    "nbf" => "not valid before",
    "exp" => "expires at: after this, refused",
    _ => "",
};

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}
