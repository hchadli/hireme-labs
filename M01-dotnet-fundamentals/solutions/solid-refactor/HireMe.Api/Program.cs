// HireMe — SOLID refactoring lab (reference solution).
// Program.cs is now only the composition root and the HTTP mapping.

var builder = WebApplication.CreateBuilder(args);

// D — the composition root: the only place that decides which concrete class is used.
// Swapping the in-memory store for EF Core later means editing these lines, nothing else.

// I — one store, exposed through two small interfaces (read / write).
builder.Services.AddSingleton<InMemoryMissions>();
builder.Services.AddSingleton<IMissionReader>(sp => sp.GetRequiredService<InMemoryMissions>());
builder.Services.AddSingleton<IMissionWriter>(sp => sp.GetRequiredService<InMemoryMissions>());
// O — adding WhatsApp later = one new class + one new line here. MissionPublisher never changes.
builder.Services.AddSingleton<INotificationChannel, EmailChannel>();
builder.Services.AddSingleton<INotificationChannel, SmsChannel>();

// D — the clock and the log are abstractions too, so a test can replace them.
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IPublicationLog, FilePublicationLog>();
builder.Services.AddScoped<MissionPublisher>();

var app = builder.Build();

// S — each endpoint only translates HTTP to a call and the result back to HTTP.
// DRY — the "title required / budget > 0" rules now live once, in Mission.Create.
app.MapPost("/v1/missions", (CreateMissionRequest request, IMissionWriter missions) =>
{
    var created = Mission.Create(missions.NextId(), request.TitleEn, request.Budget);
    if (!created.IsSuccess)
        return Results.BadRequest(created.Error);
    missions.Save(created.Value!);
    return Results.Created($"/v1/missions/{created.Value!.Id}", MissionResponse.From(created.Value!));
});

app.MapPost("/v1/missions/{id:int}/publish", (int id, PublishRequest request, MissionPublisher publisher) =>
{
    var result = publisher.Publish(id, request.ClientEmail, request.Channel);

    // An expected failure (already published) is a value, mapped to 409 — not an exception.
    return result.Status switch
    {
        PublishStatus.Published => Results.Ok(MissionResponse.From(result.Mission!)),
        PublishStatus.NotFound => Results.NotFound(),
        _ => Results.Conflict(result.Error)
    };
});

// L + I — the archive only receives IMissionReader: it cannot be asked to Save,
// so no implementation has to throw NotSupportedException any more.
app.MapGet("/v1/archive/{id:int}", (int id, IMissionReader missions) =>
    missions.Find(id) is { } mission ? Results.Ok(MissionResponse.From(mission)) : Results.NotFound());

app.Run();

public record CreateMissionRequest(string TitleEn, decimal Budget);
public record PublishRequest(string ClientEmail, string Channel);
