namespace Freelancers;

// A service: it owns the freelancers.
public record Freelancer(int Id, string Name, string Email, string Phone, string Bio, string Country, decimal DailyRate);

public static class FreelancersApi
{
    public const string Url = "http://localhost:5102";

    public static WebApplication Build()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls(Url);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        var app = builder.Build();

        app.MapGet("/v1/freelancers/{id:int}", (int id) =>
            new Freelancer(id, "Amina Haddad", "amina@hireme.test", "+32 470 00 00 00",
                           "Web developer, eight years of experience with booking systems.", "Belgium", 520m));

        return app;
    }
}
