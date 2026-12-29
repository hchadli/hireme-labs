// A05 - Authorization code + PKCE, step by step: how a web or mobile app signs a user in.
//       The cryptography is real; the identity provider is a class in this program.
// Run: dotnet run

using System.Security.Cryptography;
using System.Text;
using Spectre.Console;

Console.OutputEncoding = Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 120;   // output sent to a file: long lines are not cut

var provider = new IdentityProvider();

Title("The actors");
AnsiConsole.MarkupLine("   [blue]the app[/] (Angular, in the browser)      [green]the identity provider[/] (Entra ID)      [yellow]the API[/] (HireMe)");
AnsiConsole.MarkupLine("   [grey]The app never sees the password: the user types it on the provider's page.[/]");

Title("Step 1. The app invents a secret for THIS sign-in: the code verifier");
// In real life: 32 random bytes, new for every sign-in. Here: the example of the standard (RFC 7636), so the output never changes.
string verifier = "dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk";
AnsiConsole.MarkupLine($"   code_verifier  = [blue]{verifier}[/]   [grey]kept in the app, never sent yet[/]");

Title("Step 2. It sends only the FINGERPRINT of that secret: the code challenge");
string challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
AnsiConsole.MarkupLine($"   code_challenge = [blue]{challenge}[/]   [grey]= SHA-256 of the verifier: one way only[/]");

Title("Step 3. The browser goes to the provider's sign-in page");
AnsiConsole.MarkupLine("   [blue]app[/] ──browser redirect──► [green]provider[/]");
AnsiConsole.MarkupLine("   GET https://login.hireme.test/authorize");
AnsiConsole.MarkupLine("         ?response_type=[bold]code[/]");
AnsiConsole.MarkupLine("         &client_id=hireme-spa");
AnsiConsole.MarkupLine("         &redirect_uri=http://localhost:4200");
AnsiConsole.MarkupLine("         &scope=Missions.Read Missions.Write");
AnsiConsole.MarkupLine($"         &code_challenge=[blue]{challenge}[/]");
AnsiConsole.MarkupLine("         &code_challenge_method=S256");

Title("Step 4. The user signs in THERE; the provider sends the browser back with a code");
string code = provider.Authorize(clientId: "hireme-spa", challenge);
AnsiConsole.MarkupLine("   [green]provider[/] ──browser redirect──► [blue]app[/]");
AnsiConsole.MarkupLine($"   http://localhost:4200/?code=[red]{code}[/]   [grey]valid once, for a minute: NOT a token yet[/]");

Title("Step 5. The app exchanges the code, and now reveals the verifier");
AnsiConsole.MarkupLine("   [blue]app[/] ──POST /token: code + code_verifier──► [green]provider[/]");
AnsiConsole.MarkupLine("   [grey]the provider computes SHA-256 of the verifier and compares it with the challenge of step 3[/]");
string? token = provider.Token(code, verifier);
AnsiConsole.MarkupLine(token is not null
    ? $"   [bold green]same fingerprint: here is the access token[/]   [grey]{token}[/]"
    : "   [bold red]refused[/]");

Title("Step 6. The app calls the API with the token");
AnsiConsole.MarkupLine("   [blue]app[/] ──GET /v1/missions, header 'Authorization: Bearer <token>'──► [yellow]API[/]");

Title("Why PKCE: a thief who catches the code cannot use it");
string stolenCode = provider.Authorize(clientId: "hireme-spa", challenge);     // a new sign-in; the code travels in a URL...
AnsiConsole.MarkupLine($"   the thief reads the code in the URL: [red]{stolenCode}[/]");
string? stolen = provider.Token(stolenCode, verifier: "a-guess-because-the-verifier-never-left-the-app");
AnsiConsole.MarkupLine(stolen is null
    ? "   thief ──POST /token: code + a guessed verifier──► provider: [bold green]refused, the fingerprint does not match[/]"
    : "   [bold red]the thief received a token[/]");
AnsiConsole.MarkupLine("   [bold]The code alone is worthless. That is what PKCE adds (say \"pixy\": Proof Key for Code Exchange).[/]");

static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

// Plays Entra ID: it remembers which challenge came with which code.
public class IdentityProvider
{
    private readonly Dictionary<string, string> challengeByCode = [];
    private int signIns;

    public string Authorize(string clientId, string challenge)
    {
        // (here the real provider shows its sign-in page and checks the password)
        string code = signIns++ == 0 ? "SplxlOBeZQQYbYS6WxSbIA" : "Qcb0Orv1zh30vL1MPRsbm-diHiMwcLyZvn1arpZv-Jxf_11jnpEX3Tgfvk";
        challengeByCode[code] = challenge;
        return code;
    }

    public string? Token(string code, string verifier)
    {
        if (!challengeByCode.Remove(code, out string? expected)) return null;        // unknown code, or already used

        string actual = Convert.ToBase64String(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)))
                               .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return actual == expected ? "eyJhbGciOi...(a JWT, like in demo A01)" : null;
    }
}
