namespace MobileBff;

// The BFF of the MOBILE app. It has no project reference to the services: it only knows their addresses.
// It contains no business rule: it calls, gathers and reshapes.

// Where the three services live.
public record ServiceAddresses(string Missions, string Freelancers, string Reviews);

// What the BFF reads from the services: only the fields it needs. The rest of the JSON is ignored.
public record MissionDto(string Title, int FreelancerId);
public record FreelancerDto(int Id, string Name);
public record ReviewDto(int Rating);

// What the BFF returns: exactly what the phone screen displays.
public record MissionScreen(string MissionTitle, string FreelancerName, double AverageRating);

public static class MobileBffApp
{
    public const string Url = "http://localhost:5200";

    public static WebApplication Build(ServiceAddresses services)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls(Url);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);

        builder.Services.AddHttpClient("missions", client => client.BaseAddress = new Uri(services.Missions));
        builder.Services.AddHttpClient("freelancers", client => client.BaseAddress = new Uri(services.Freelancers));
        builder.Services.AddHttpClient("reviews", client => client.BaseAddress = new Uri(services.Reviews));

        var app = builder.Build();

        // ONE endpoint for ONE screen of the mobile app.
        app.MapGet("/mobile/missions/{id:int}", async (int id, IHttpClientFactory http) =>
        {
            var mission = await http.CreateClient("missions").GetFromJsonAsync<MissionDto>($"/v1/missions/{id}");
            var freelancer = await http.CreateClient("freelancers").GetFromJsonAsync<FreelancerDto>($"/v1/freelancers/{mission!.FreelancerId}");
            var reviews = await http.CreateClient("reviews").GetFromJsonAsync<List<ReviewDto>>($"/v1/freelancers/{freelancer!.Id}/reviews");

            double average = Math.Round(reviews!.Average(review => review.Rating), 1);
            return new MissionScreen(mission.Title, freelancer.Name, average);
        });

        return app;
    }
}
