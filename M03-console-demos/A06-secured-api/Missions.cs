namespace HireMe.Api;

public record NewMission(string Title, decimal Budget);

public record NewBudget(decimal Budget);

public class Mission
{
    public int Id { get; init; }
    public string Title { get; init; } = "";
    public decimal Budget { get; set; }
    public string OwnerId { get; init; } = "";      // the 'sub' of the token that created it
}

// Storage in memory: enough for a demo about security.
public class MissionStore
{
    private readonly List<Mission> missions =
    [
        new() { Id = 1, Title = "Booking website", Budget = 4500m, OwnerId = "seed" },
        new() { Id = 2, Title = "Logo redesign", Budget = 1200m, OwnerId = "seed" },
    ];

    public IReadOnlyList<Mission> All => missions;

    public Mission? Find(int id) => missions.FirstOrDefault(mission => mission.Id == id);

    public Mission Add(string title, decimal budget, string ownerId)
    {
        var mission = new Mission { Id = missions.Max(m => m.Id) + 1, Title = title, Budget = budget, OwnerId = ownerId };
        missions.Add(mission);
        return mission;
    }

    public bool Remove(int id) => missions.RemoveAll(mission => mission.Id == id) > 0;
}
