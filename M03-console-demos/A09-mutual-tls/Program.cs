// A09 - Mutual TLS: API A calls API B, and each one proves who it is with a certificate.
//       A small certificate authority (CA) is created here, in memory. Nothing is installed on your PC.
// Run: dotnet run

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using Spectre.Console;

Console.OutputEncoding = Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 120;   // output sent to a file: long lines are not cut

Title("1. The authority (CA) creates itself");
X509Certificate2 authority = Certificates.CreateAuthority("HireMe CA");
X509Certificate2 authorityPublic = Certificates.PublicPart(authority);
Show(authority, "it signed itself: this is a ROOT certificate");

Title("2. API A asks for a certificate");
using RSA keyOfA = RSA.Create(2048);
byte[] requestOfA = Certificates.AskForCertificate("api-a", keyOfA);
AnsiConsole.MarkupLine("   [blue]API A[/] makes two keys: a [green]public[/] one and a [red]private[/] one");
AnsiConsole.MarkupLine("   [blue]API A[/] ──request: my name + my [green]public[/] key──► [yellow]CA[/]      [grey]the private key stays in API A[/]");
X509Certificate2 signedForA = Certificates.Sign(requestOfA, authority);
AnsiConsole.MarkupLine("   [blue]API A[/] ◄──the same thing, signed: a certificate── [yellow]CA[/]");
Show(signedForA, $"contains a private key? {YesNo(signedForA.HasPrivateKey)}");
X509Certificate2 certificateOfA = Certificates.Join(signedForA, keyOfA);

Title("3. API B gets one too, in the same way");
X509Certificate2 certificateOfB = Certificates.Create("api-b", authority);
Show(certificateOfB, "the one it shows to its callers");

Title("4. Who holds what");
var files = new Table().Border(TableBorder.Rounded).AddColumns("", "Its own certificate", "Its own private key", "To check the other one");
files.AddRow("[blue]API A[/]", "api-a", "[red]yes, secret[/]", "the public certificate of the CA");
files.AddRow("[green]API B[/]", "api-b", "[red]yes, secret[/]", "the public certificate of the CA");
AnsiConsole.Write(files);
AnsiConsole.MarkupLine("   [bold]API B has never received the certificate of API A.[/] It will see it during the call.");

await using WebApplication apiB = await StartApiB(certificateOfB, trusted: authorityPublic, port: 5351);

Title("5. API A calls API B");
AnsiConsole.MarkupLine("   [blue]API A[/] ──hello──► [green]API B[/]");
AnsiConsole.MarkupLine("   [blue]API A[/] ◄──my certificate: api-b── [green]API B[/]      [grey]A checks: signed by our CA?  This half is ordinary HTTPS.[/]");
AnsiConsole.MarkupLine("   [blue]API A[/] ──my certificate: api-a──► [green]API B[/]      [grey]B checks: signed by our CA?  This half makes it MUTUAL.[/]");
AnsiConsole.MarkupLine($"   [blue]API A[/] ──GET /payments──► [green]API B[/]             {await Call(5351, certificateOfA)}");

Title("6. Five callers, one API B");
X509Certificate2 certificateOfC = Certificates.Create("api-c", authority);
X509Certificate2 fakeAuthority = Certificates.CreateAuthority("HireMe CA");            // same name, other keys
X509Certificate2 forged = Certificates.Create("api-a", fakeAuthority);

var calls = new Table().Border(TableBorder.Rounded).AddColumns("The caller shows", "Answer of API B", "Why");
calls.AddRow("the certificate of api-a", await Call(5351, certificateOfA), "signed by our CA, and api-a is allowed");
calls.AddRow("nothing", await Call(5351, null), "API B requires a certificate");
calls.AddRow("a forged 'api-a', signed by a fake CA", await Call(5351, forged), "right name, wrong signature");
calls.AddRow("the public part of api-a, copied", await Call(5351, signedForA), "without the private key, it proves nothing");
calls.AddRow("the certificate of api-c", await Call(5351, certificateOfC), "we know who it is, but it has no right here");
AnsiConsole.Write(calls);

Title("7. The other direction: a false API B");
await using WebApplication falseB = await StartApiB(Certificates.Create("api-b", fakeAuthority), trusted: authorityPublic, port: 5352);
AnsiConsole.MarkupLine($"   [blue]API A[/] ──hello──► [red]false API B[/]             {await Call(5352, certificateOfA)}");
AnsiConsole.MarkupLine("   API A refuses to go on: the certificate of this server is not signed by our CA.");

Title("8. The other way: API B received the public certificate of API A in advance");
X509Certificate2 selfSigned = Certificates.CreateSelfSigned("api-a");
X509Certificate2 givenToB = Certificates.PublicPart(selfSigned);          // sent once, by mail or in a portal: it is not a secret
await using WebApplication pinnedB = await StartApiB(certificateOfB, trusted: givenToB, port: 5353);
X509Certificate2 renewed = Certificates.CreateSelfSigned("api-a");
AnsiConsole.MarkupLine($"   API A shows that certificate                  {await Call(5353, selfSigned)}");
AnsiConsole.MarkupLine($"   next month, API A shows its new certificate   {await Call(5353, renewed)}");
AnsiConsole.MarkupLine("   It works without a CA, but every renewal must be sent to API B again.");

Title("9. Two companies, two authorities");
X509Certificate2 partnerAuthority = Certificates.CreateAuthority("Partner CA");
X509Certificate2 partnerA = Certificates.Create("api-a", partnerAuthority);
await using WebApplication openB = await StartApiB(certificateOfB, trusted: Certificates.PublicPart(partnerAuthority), port: 5354);
AnsiConsole.MarkupLine("   API A has a certificate signed by [bold]Partner CA[/]. API B has one signed by [bold]HireMe CA[/].");
AnsiConsole.MarkupLine($"   API B trusts only HireMe CA                   {await Call(5351, partnerA)}");
AnsiConsole.MarkupLine($"   API B was given the Partner CA beforehand     {await Call(5354, partnerA)}");
AnsiConsole.MarkupLine("   Each side must already trust the authority of the OTHER side.");

// ---------------------------------------------------------------------------------------------------------------

// API B: it shows its certificate, requires one from the caller, and accepts only what it trusts.
async Task<WebApplication> StartApiB(X509Certificate2 certificate, X509Certificate2 trusted, int port)
{
    var builder = WebApplication.CreateBuilder();
    builder.Logging.ClearProviders();
    builder.WebHost.ConfigureKestrel(kestrel => kestrel.ListenLocalhost(port, listen => listen.UseHttps(https =>
    {
        https.ServerCertificate = certificate;
        https.ClientCertificateMode = ClientCertificateMode.RequireCertificate;
        https.OnAuthenticate = (_, tls) => tls.CertificateChainPolicy = Certificates.TrustOnly(trusted);
    })));

    var app = builder.Build();
    app.MapGet("/payments", (HttpContext http) =>
    {
        string caller = http.Connection.ClientCertificate!.GetNameInfo(X509NameType.SimpleName, forIssuer: false);
        return caller == "api-a" ? Results.Ok() : Results.StatusCode(403);
    });
    await app.StartAsync();
    return app;
}

// The caller: it shows its certificate, and trusts only our authority. The same rule as in API B.
async Task<string> Call(int port, X509Certificate2? certificate)
{
    var handler = new SocketsHttpHandler();
    handler.SslOptions.CertificateChainPolicy = Certificates.TrustOnly(authorityPublic);
    if (certificate is not null) handler.SslOptions.ClientCertificates = [certificate];

    using var client = new HttpClient(handler);
    try
    {
        var response = await client.GetAsync($"https://localhost:{port}/payments");
        int code = (int)response.StatusCode;
        return code == 200 ? "[bold green]200 OK[/]" : $"[bold yellow]{code} {response.StatusCode}[/]";
    }
    catch (HttpRequestException)
    {
        return "[bold red]no connection[/]";      // refused before any HTTP: there is no status code at all
    }
}

static void Show(X509Certificate2 certificate, string remark) => AnsiConsole.MarkupLine(
    $"   certificate   for: [bold]{certificate.GetNameInfo(X509NameType.SimpleName, false)}[/]   " +
    $"signed by: [bold]{certificate.GetNameInfo(X509NameType.SimpleName, true)}[/]   [grey]{remark}[/]");

static string YesNo(bool value) => value ? "yes" : "no";

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}
