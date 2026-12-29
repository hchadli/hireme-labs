// A07 - A program with NO user (a nightly job, a "daemon") calls the API: client credentials.
// Before the first run, give it YOUR ids. The secret never goes in a file of the repository:
//   dotnet user-secrets set "TenantId" "<your tenant id>"
//   dotnet user-secrets set "ClientId" "<the client id of hireme-daemon>"
//   dotnet user-secrets set "ClientSecret" "<its secret>"
//   dotnet user-secrets set "ApiClientId" "<the client id of hireme-api>"
// Start the API (demo A06) with: dotnet run --launch-profile entra      Then here: dotnet run

using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Spectre.Console;

Console.OutputEncoding = Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

IConfiguration settings = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
string? tenantId = settings["TenantId"], clientId = settings["ClientId"], secret = settings["ClientSecret"], apiClientId = settings["ApiClientId"];
if (tenantId is null || clientId is null || secret is null || apiClientId is null)
{
    AnsiConsole.MarkupLine("[red]Missing settings.[/] Read the first lines of Program.cs: four 'dotnet user-secrets set' commands.");
    return;
}

const string ApiUrl = "http://localhost:5080";
using var http = new HttpClient();

Title("The picture: two actors only, no browser, no user");
AnsiConsole.MarkupLine("   [blue]daemon[/] ──1. my id + my secret──► [green]Entra ID[/]");
AnsiConsole.MarkupLine("   [blue]daemon[/] ◄──2. an access token──── [green]Entra ID[/]");
AnsiConsole.MarkupLine("   [blue]daemon[/] ──3. GET /v1/missions + the token──► [yellow]HireMe API[/]");

Title("1. Ask for a token: one POST, with the id and the secret of the PROGRAM");
AnsiConsole.MarkupLine("   POST https://login.microsoftonline.com/[grey]<tenant>[/]/oauth2/v2.0/token");
AnsiConsole.MarkupLine("        grant_type    = [bold]client_credentials[/]");
AnsiConsole.MarkupLine("        client_id     = [grey]<the id of hireme-daemon>[/]");
AnsiConsole.MarkupLine("        client_secret = [grey]<read from user-secrets, never written in the code>[/]");
AnsiConsole.MarkupLine("        scope         = api://[grey]<the id of hireme-api>[/]/.default");

HttpResponseMessage tokenResponse = await http.PostAsync(
    $"https://login.microsoftonline.com/{tenantId}/oauth2/v2.0/token",
    new FormUrlEncodedContent(new Dictionary<string, string>
    {
        ["grant_type"] = "client_credentials",
        ["client_id"] = clientId,
        ["client_secret"] = secret,
        ["scope"] = $"api://{apiClientId}/.default",      // ".default" = everything an administrator granted to this program
    }));

using JsonDocument tokenJson = JsonDocument.Parse(await tokenResponse.Content.ReadAsStringAsync());
if (!tokenResponse.IsSuccessStatusCode)
{
    AnsiConsole.MarkupLine($"   [bold red]{(int)tokenResponse.StatusCode}[/] {Markup.Escape(tokenJson.RootElement.GetProperty("error_description").GetString()!.Split('\n', '\r')[0])}");
    return;
}
string token = tokenJson.RootElement.GetProperty("access_token").GetString()!;
AnsiConsole.MarkupLine($"   [bold green]200[/] a token, valid {tokenJson.RootElement.GetProperty("expires_in").GetInt32() / 60} minutes");

Title("2. What is in this token: a program, not a person");
using JsonDocument payload = JsonDocument.Parse(Convert.FromBase64String(Pad(token.Split('.')[1])));
var claims = new Table().Border(TableBorder.Rounded).AddColumn("Claim").AddColumn("Value").AddColumn("What it says");
Row("aud", "made for hireme-api");
Row("roles", "the APPLICATION permission granted by an administrator");
Row("scp", "no scope: nobody signed in, nobody delegated anything");
Row("name", "no name: there is no user");
Row("azp", "the program that asked");
AnsiConsole.Write(new Padder(claims, new Padding(3, 0, 0, 0)));

Title("3. Call the API with the token");
await Call(HttpMethod.Get, "/v1/missions", "reading: allowed by Missions.Read.All");
await Call(HttpMethod.Delete, "/v1/missions/1", "deleting: this program has no such right");

async Task Call(HttpMethod method, string path, string why)
{
    var request = new HttpRequestMessage(method, ApiUrl + path);
    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    try
    {
        HttpResponseMessage response = await http.SendAsync(request);
        int status = (int)response.StatusCode;
        AnsiConsole.MarkupLine($"   {method,-6} {path,-18} [bold {(status < 300 ? "green" : "red")}]{status} {response.StatusCode}[/]   [grey]{why}[/]");
    }
    catch (HttpRequestException)
    {
        AnsiConsole.MarkupLine($"   {method,-6} {path,-18} [bold red]no answer[/]: start demo A06 first, with 'dotnet run --launch-profile entra'");
    }
}

void Row(string claim, string meaning)
{
    bool present = payload.RootElement.TryGetProperty(claim, out JsonElement value);
    string text = !present ? "[grey](absent)[/]" : Markup.Escape(Hide(value.ToString()));
    claims.AddRow($"[green]{claim}[/]", text, meaning);
}

static string Hide(string text) =>        // ids are not secret, but they do not belong on a slide
    System.Text.RegularExpressions.Regex.Replace(text, "[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}", "<id>");

static string Pad(string base64Url)
{
    string text = base64Url.Replace('-', '+').Replace('_', '/');
    return text.PadRight(text.Length + (4 - text.Length % 4) % 4, '=');
}

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}
