// P13 - BFF (backend for frontend): one endpoint shaped for one screen.
// Run: dotnet run

using System.Text.Json;
using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut
System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;   // same output on every PC

// The screen of the mobile app shows: the mission title, the freelancer's name, the average rating.

Title("WITHOUT a BFF: the phone calls three services itself");
var direct = new Tree("[bold]phone[/]  (slow mobile network)");
direct.AddNode("[red]call 1[/] ──► MissionService");
direct.AddNode("[red]call 2[/] ──► FreelancerService");
direct.AddNode("[red]call 3[/] ──► ReviewService");
AnsiConsole.Write(new Padder(direct, new Padding(3, 0, 0, 0)));

var counter = new CallCounter();
var missions = new MissionService(counter);
var freelancers = new FreelancerService(counter);
var reviews = new ReviewService(counter);

int bytes = Size(missions.Get(7)) + Size(freelancers.Get(3)) + Size(reviews.GetFor(3));
AnsiConsole.MarkupLine($"   calls made by the phone : [bold red]{counter.FromPhone}[/]");
AnsiConsole.MarkupLine($"   data received           : [bold red]{bytes} bytes[/], to display 3 values");

Title("WITH a BFF: the phone calls one endpoint, made for this screen");
var through = new Tree("[bold]phone[/]  (slow mobile network)");
var bffNode = through.AddNode("[green]call 1[/] ──► [bold green]BFF[/]  (inside the data centre: fast network)");
bffNode.AddNode("MissionService");
bffNode.AddNode("FreelancerService");
bffNode.AddNode("ReviewService");
AnsiConsole.Write(new Padder(through, new Padding(3, 0, 0, 0)));

counter = new CallCounter();
var bff = new MobileBff(new MissionService(counter), new FreelancerService(counter), new ReviewService(counter), counter);

MissionScreen screen = bff.GetMissionScreen(missionId: 7);
AnsiConsole.MarkupLine($"   calls made by the phone : [bold green]{counter.FromPhone}[/]");
AnsiConsole.MarkupLine($"   data received           : [bold green]{Size(screen)} bytes[/]");
AnsiConsole.MarkupLine($"   the screen              : {screen.MissionTitle} | {screen.FreelancerName} | {screen.AverageRating}/5");
AnsiConsole.MarkupLine($"   calls made by the BFF   : {counter.FromServer}   [grey](server to server: fast, and invisible to the phone)[/]");

static int Size(object value) => JsonSerializer.SerializeToUtf8Bytes(value).Length;

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

public class CallCounter
{
    public int FromPhone { get; set; }
    public int FromServer { get; set; }
    public bool InsideBff { get; set; }

    public void Count()
    {
        if (InsideBff) FromServer++; else FromPhone++;
    }
}

public record Mission(int Id, string Title, string Description, decimal Budget, string Status, DateTime CreatedOn, int ClientId, int FreelancerId);
public record Freelancer(int Id, string Name, string Email, string Phone, string Bio, string Country, decimal DailyRate);
public record Review(int Id, int Rating, string Comment, DateTime WrittenOn);

public class MissionService(CallCounter counter)
{
    public Mission Get(int id)
    {
        counter.Count();
        return new Mission(id, "Booking website", "A site where clients book a table and pay a deposit online.", 4500m, "InProgress", new DateTime(2026, 11, 3), 12, 3);
    }
}

public class FreelancerService(CallCounter counter)
{
    public Freelancer Get(int id)
    {
        counter.Count();
        return new Freelancer(id, "Amina Haddad", "amina@hireme.test", "+32 470 00 00 00", "Web developer, eight years of experience with booking systems.", "Belgium", 520m);
    }
}

public class ReviewService(CallCounter counter)
{
    public List<Review> GetFor(int freelancerId)
    {
        counter.Count();
        return
        [
            new Review(1, 5, "Delivered early, very clear communication.", new DateTime(2026, 6, 1)),
            new Review(2, 4, "Good work, one small delay.", new DateTime(2026, 8, 19)),
            new Review(3, 5, "Would hire again.", new DateTime(2026, 10, 2)),
        ];
    }
}

// Exactly what the screen displays, nothing more.
public record MissionScreen(string MissionTitle, string FreelancerName, double AverageRating);

public class MobileBff(MissionService missions, FreelancerService freelancers, ReviewService reviews, CallCounter counter)
{
    public MissionScreen GetMissionScreen(int missionId)
    {
        counter.Count();            // the one call made by the phone
        counter.InsideBff = true;   // from here on, the BFF calls the services itself

        Mission mission = missions.Get(missionId);
        Freelancer freelancer = freelancers.Get(mission.FreelancerId);
        double average = reviews.GetFor(freelancer.Id).Average(review => review.Rating);

        counter.InsideBff = false;
        return new MissionScreen(mission.Title, freelancer.Name, Math.Round(average, 1));
    }
}
