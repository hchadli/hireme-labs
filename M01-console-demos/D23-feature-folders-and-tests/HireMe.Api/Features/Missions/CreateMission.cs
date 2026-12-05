using FluentValidation;
using HireMe.Api.Common;
using HireMe.Api.Data;

namespace HireMe.Api.Features.Missions;

public record CreateMissionRequest(string Title, decimal Budget, string ClientEmail);

public class CreateMissionValidator : AbstractValidator<CreateMissionRequest>
{
    public CreateMissionValidator()
    {
        RuleFor(r => r.Title).NotEmpty().MaximumLength(200);
        RuleFor(r => r.Budget).GreaterThan(0);
        RuleFor(r => r.ClientEmail).NotEmpty().EmailAddress();
    }
}

public record MissionResponse(int Id, string Title, decimal Budget, MissionStatus Status)
{
    public static MissionResponse From(Mission mission) =>
        new(mission.Id, mission.Title, mission.Budget, mission.Status);
}

public static class CreateMissionEndpoint
{
    public static void MapCreateMission(this IEndpointRouteBuilder app)
    {
        app.MapPost("/v1/missions", async (CreateMissionRequest request,
            IValidator<CreateMissionRequest> validator, HireMeDbContext db,
            IEmailSender email, CancellationToken ct) =>
        {
            var validation = await validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.ToDictionary());
            var mission = new Mission { Title = request.Title, Budget = request.Budget };
            db.Missions.Add(mission);
            await db.SaveChangesAsync(ct);
            await email.SendAsync(request.ClientEmail, "Your mission is published", mission.Title, ct);
            return Results.Created($"/v1/missions/{mission.Id}", MissionResponse.From(mission));
        });
    }
}
