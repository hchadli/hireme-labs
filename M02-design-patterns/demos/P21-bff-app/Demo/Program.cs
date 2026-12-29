// P21 - A real BFF: five small web applications that talk over HTTP, and how the code is organised.
// Run: dotnet run --project Demo
// This program starts the five applications, then plays the phone and the website.

using System.Text.Json;
using Freelancers;
using Missions;
using MobileBff;
using Reviews;
using Spectre.Console;
using WebBff;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;   // same output on every PC

// ---------- start the five applications, and count the calls each service receives ----------
var received = new Dictionary<string, int> { ["Missions"] = 0, ["Freelancers"] = 0, ["Reviews"] = 0 };

WebApplication missions = MissionsApi.Build();
WebApplication freelancers = FreelancersApi.Build();
WebApplication reviews = ReviewsApi.Build();
Count(missions, "Missions");
Count(freelancers, "Freelancers");
Count(reviews, "Reviews");

WebApplication mobileBff = MobileBffApp.Build(new MobileBff.ServiceAddresses(MissionsApi.Url, FreelancersApi.Url, ReviewsApi.Url));
WebApplication webBff = WebBffApp.Build(new WebBff.ServiceAddresses(MissionsApi.Url, FreelancersApi.Url, ReviewsApi.Url));

WebApplication[] applications = [missions, freelancers, reviews, mobileBff, webBff];
foreach (var application in applications) await application.StartAsync();

// ---------- the picture ----------
Title("How the solution is organised: one project per application");
var solution = new Tree("[bold]P21-bff-app[/]");
solution.AddNode($"[green]Mobile.Bff[/]       {MobileBffApp.Url}   the backend of the [bold]mobile app[/]: 1 endpoint per screen");
solution.AddNode($"[green]Web.Bff[/]          {WebBffApp.Url}   the backend of the [bold]website[/]: other screens, other shapes");
solution.AddNode($"[blue]Missions.Api[/]     {MissionsApi.Url}   a service: complete missions");
solution.AddNode($"[blue]Freelancers.Api[/]  {FreelancersApi.Url}   a service: complete freelancers");
solution.AddNode($"[blue]Reviews.Api[/]      {ReviewsApi.Url}   a service: complete reviews");
solution.AddNode("[grey]Demo[/]             this program: it starts the five others and plays the phone");
AnsiConsole.Write(new Padder(solution, new Padding(3, 0, 0, 0)));

Title("Who calls whom");
var calls = new Tree("[bold]phone[/]");
var mobileNode = calls.AddNode("[green]Mobile.Bff[/]  /mobile/missions/7");
mobileNode.AddNode("[blue]Missions.Api[/]     /v1/missions/7");
mobileNode.AddNode("[blue]Freelancers.Api[/]  /v1/freelancers/3");
mobileNode.AddNode("[blue]Reviews.Api[/]      /v1/freelancers/3/reviews");
var browser = new Tree("[bold]browser[/]");
browser.AddNode("[green]Web.Bff[/]  /web/missions/7").AddNode("[blue]the same three services[/]");
AnsiConsole.Write(new Padder(new Columns(calls, browser), new Padding(3, 0, 0, 0)));
AnsiConsole.MarkupLine("   [grey]A BFF has no project reference to a service: it only knows an address, and speaks HTTP.[/]");

using var device = new HttpClient();   // plays the phone, then the browser

// ---------- without a BFF ----------
Title("WITHOUT a BFF: the phone calls the three services itself");
int bytes = 0;
bytes += await Get(device, MissionsApi.Url + "/v1/missions/7");
bytes += await Get(device, FreelancersApi.Url + "/v1/freelancers/3");
bytes += await Get(device, ReviewsApi.Url + "/v1/freelancers/3/reviews");
AnsiConsole.MarkupLine($"   calls made by the phone : [bold red]3[/]");
AnsiConsole.MarkupLine($"   data received           : [bold red]{bytes} bytes[/], to display 3 values");

// ---------- with the mobile BFF ----------
Title("WITH the mobile BFF: one call, one small answer");
Reset(received);
string mobileJson = await device.GetStringAsync(MobileBffApp.Url + "/mobile/missions/7");
AnsiConsole.MarkupLine("   GET /mobile/missions/7");
AnsiConsole.MarkupLine("   [green]" + Markup.Escape(mobileJson) + "[/]");
AnsiConsole.MarkupLine($"   calls made by the phone : [bold green]1[/]");
AnsiConsole.MarkupLine($"   data received           : [bold green]{mobileJson.Length} bytes[/]");
AnsiConsole.MarkupLine($"   calls received by the services: Missions {received["Missions"]}, Freelancers {received["Freelancers"]}, Reviews {received["Reviews"]}   [grey](made by the BFF, server to server)[/]");

// ---------- with the web BFF ----------
Title("WITH the web BFF: the same services, another shape for another screen");
string webJson = await device.GetStringAsync(WebBffApp.Url + "/web/missions/7");
using JsonDocument page = JsonDocument.Parse(webJson);
AnsiConsole.MarkupLine("   GET /web/missions/7");
AnsiConsole.MarkupLine($"   fields for the phone   : [green]3[/]   missionTitle, freelancerName, averageRating");
AnsiConsole.MarkupLine($"   fields for the website : [green]{page.RootElement.EnumerateObject().Count()}[/]   title, description, budget, status, the freelancer, the rating, and every review");
AnsiConsole.MarkupLine($"   data received          : {webJson.Length} bytes");
AnsiConsole.MarkupLine("   [bold]Each frontend has its own backend: the website can change without touching the mobile app.[/]");

// ---------- try it yourself ----------
if (!Console.IsInputRedirected && !Console.IsOutputRedirected)
{
    Title("Try it in your browser: the five applications are still running");
    AnsiConsole.MarkupLine($"   {MobileBffApp.Url}/mobile/missions/7");
    AnsiConsole.MarkupLine($"   {WebBffApp.Url}/web/missions/7");
    AnsiConsole.MarkupLine($"   {MissionsApi.Url}/v1/missions/7");
    AnsiConsole.MarkupLine("   [yellow]Press Enter to stop.[/]");
    Console.ReadLine();
}

foreach (var application in applications) await application.StopAsync();

// One GET; returns the size of the answer.
static async Task<int> Get(HttpClient client, string url)
{
    byte[] body = await client.GetByteArrayAsync(url);
    AnsiConsole.MarkupLine($"   GET {url}   [grey]{body.Length} bytes[/]");
    return body.Length;
}

// Counts every request an application receives.
void Count(WebApplication application, string name) =>
    application.Use(async (context, next) =>
    {
        received[name]++;
        await next(context);
    });

static void Reset(Dictionary<string, int> counters)
{
    foreach (string name in counters.Keys.ToList()) counters[name] = 0;
}

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}
