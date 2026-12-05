// HireMe — SOLID refactoring lab (starter).
// This code works. Your job is to find what makes it hard to change, then fix it.
//
// Endpoints:
//   POST /v1/missions               create a mission (status Draft)
//   POST /v1/missions/{id}/publish  publish a mission and notify the client
//   GET  /v1/archive/{id}           read a mission from the archive

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Create a mission
app.MapPost("/v1/missions", (CreateMissionRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.TitleEn))
        return Results.BadRequest("Title is required");
    if (request.Budget <= 0)
        return Results.BadRequest("Budget must be greater than 0");

    var mission = new Mission
    {
        Id = Database.Missions.Count + 1,
        TitleEn = request.TitleEn,
        Budget = request.Budget,
        Status = "Draft"
    };
    Database.Missions.Add(mission);
    return Results.Created($"/v1/missions/{mission.Id}", mission);
});

// Publish a mission
app.MapPost("/v1/missions/{id:int}/publish", (int id, PublishRequest request) =>
    new MissionService().Publish(id, request));

// Read a mission from the archive
app.MapGet("/v1/archive/{id:int}", (int id) =>
{
    IMissionRepository repository = new ArchiveRepository();
    var mission = repository.GetById(id);
    repository.Save(mission!);
    return Results.Ok(mission);
});

app.Run();

/// <summary>Body of POST /v1/missions.</summary>
public record CreateMissionRequest(string TitleEn, decimal Budget);

/// <summary>Body of POST /v1/missions/{id}/publish. Channel is "email" or "sms".</summary>
public record PublishRequest(string ClientEmail, string Channel);
