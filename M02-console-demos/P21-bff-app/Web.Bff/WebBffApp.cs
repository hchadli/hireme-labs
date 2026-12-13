namespace WebBff;

// The BFF of the WEBSITE. Same services, another screen: a wide page that shows much more than the phone.
// A second BFF, so that the website can change without touching the mobile app.

public record ServiceAddresses(string Missions, string Freelancers, string Reviews);

public record MissionDto(string Title, string Description, decimal Budget, string Status, int FreelancerId);
public record FreelancerDto(int Id, string Name, string Bio, string Country);
public record ReviewDto(int Rating, string Comment);

// What the web page displays.
public record MissionPage(string Title, string Description, decimal Budget, string Status,
                          string FreelancerName, string FreelancerBio, string FreelancerCountry,
                          double AverageRating, List<ReviewDto> Reviews);

public static class WebBffApp
{
    public const string Url = "http://localhost:5300";

    public static WebApplication Build(ServiceAddresses services)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls(Url);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);

        builder.Services.AddHttpClient("missions", client => client.BaseAddress = new Uri(services.Missions));
        builder.Services.AddHttpClient("freelancers", client => client.BaseAddress = new Uri(services.Freelancers));
        builder.Services.AddHttpClient("reviews", client => client.BaseAddress = new Uri(services.Reviews));

        var app = builder.Build();

        app.MapGet("/web/missions/{id:int}", async (int id, IHttpClientFactory http) =>
        {
            var mission = await http.CreateClient("missions").GetFromJsonAsync<MissionDto>($"/v1/missions/{id}");
            var freelancer = await http.CreateClient("freelancers").GetFromJsonAsync<FreelancerDto>($"/v1/freelancers/{mission!.FreelancerId}");
            var reviews = await http.CreateClient("reviews").GetFromJsonAsync<List<ReviewDto>>($"/v1/freelancers/{freelancer!.Id}/reviews");

            double average = Math.Round(reviews!.Average(review => review.Rating), 1);
            return new MissionPage(mission.Title, mission.Description, mission.Budget, mission.Status,
                                   freelancer.Name, freelancer.Bio, freelancer.Country, average, reviews!);
        });

        return app;
    }
}
