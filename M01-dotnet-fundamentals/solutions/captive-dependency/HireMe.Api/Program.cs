using HireMe.Api;
using Microsoft.EntityFrameworkCore;

// layer: API startup (Program.cs)
var builder = WebApplication.CreateBuilder(args);

// 1. Registration: who builds what, and for how long
builder.Services.AddDbContext<HireMeDbContext>(o => o.UseInMemoryDatabase("HireMe"));   // scoped
builder.Services.AddSingleton<IEmailSender, ConsoleEmailSender>();
builder.Services.AddScoped<MissionNotifier>();   // was AddSingleton: it kept one DbContext forever

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<HireMeDbContext>().Seed();
}

// 2. Endpoints
var missions = app.MapGroup("/v1/missions");

// Publish a mission and notify its client
missions.MapPost("/{id:int}/publish", async (
    int id, HireMeDbContext db, MissionNotifier notifier, CancellationToken ct) =>
{
    Console.WriteLine($"[evidence] endpoint DbContext {db.ContextId.InstanceId}");

    var mission = await db.Missions.FindAsync([id], ct);
    if (mission is null) return Results.NotFound();
    if (mission.Status != MissionStatus.Draft) return Results.Conflict();

    mission.Status = MissionStatus.Open;
    await db.SaveChangesAsync(ct);

    await notifier.NotifyPublishedAsync(mission.Id, ct);

    return Results.Ok(new { mission.Id, Status = mission.Status.ToString() });
});

// Change the e-mail address of a client
app.MapPut("/v1/clients/{id:int}/email", async (
    int id, string value, HireMeDbContext db, CancellationToken ct) =>
{
    var client = await db.Clients.FindAsync([id], ct);
    if (client is null) return Results.NotFound();

    client.Email = value;
    await db.SaveChangesAsync(ct);

    return Results.Ok(new { client.Id, client.Email });
});

app.Run();
