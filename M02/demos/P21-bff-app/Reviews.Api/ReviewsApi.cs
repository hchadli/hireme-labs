namespace Reviews;

// A service: it owns the reviews written about freelancers.
public record Review(int Id, int Rating, string Comment, DateTime WrittenOn);

public static class ReviewsApi
{
    public const string Url = "http://localhost:5103";

    public static WebApplication Build()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls(Url);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        var app = builder.Build();

        app.MapGet("/v1/freelancers/{freelancerId:int}/reviews", (int freelancerId) => new[]
        {
            new Review(1, 5, "Delivered early, very clear communication.", new DateTime(2026, 6, 1)),
            new Review(2, 4, "Good work, one small delay.", new DateTime(2026, 8, 19)),
            new Review(3, 5, "Would hire again.", new DateTime(2026, 10, 2)),
        });

        return app;
    }
}
