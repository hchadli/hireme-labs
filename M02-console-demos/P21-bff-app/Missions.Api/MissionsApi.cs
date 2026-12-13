namespace Missions;

// A service: it owns the missions and returns COMPLETE objects, because it serves everybody.
public record Mission(int Id, string Title, string Description, decimal Budget, string Status,
                      DateTime CreatedOn, int ClientId, int FreelancerId);

public static class MissionsApi
{
    public const string Url = "http://localhost:5101";

    public static WebApplication Build()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls(Url);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);   // a quiet console
        var app = builder.Build();

        app.MapGet("/v1/missions/{id:int}", (int id) =>
            new Mission(id, "Booking website", "A site where clients book a table and pay a deposit online.",
                        4500m, "InProgress", new DateTime(2026, 11, 3), ClientId: 12, FreelancerId: 3));

        return app;
    }
}
