namespace HireMe.Application;

// One use case: "list the missions".
public record GetMissions;
public record MissionSummary(string Title, decimal Budget);

public class GetMissionsHandler(IMissionRepository repository)
{
    public IReadOnlyList<MissionSummary> Handle(GetMissions query) =>
        repository.GetAll()
                  .Select(mission => new MissionSummary(mission.Title, mission.Budget))
                  .ToList();
}
