// Encapsulation + DRY: the budget rule and the status rule live in one place, inside Mission.
public class Mission
{
    public int Id { get; }
    public string TitleEn { get; }
    public decimal Budget { get; }
    public MissionStatus Status { get; private set; }

    private Mission(int id, string titleEn, decimal budget)
    {
        Id = id;
        TitleEn = titleEn;
        Budget = budget;
        Status = MissionStatus.Draft;
    }

    // The only way to build a Mission: it cannot exist without a title or with a budget <= 0.
    public static Result<Mission> Create(int id, string titleEn, decimal budget)
    {
        if (string.IsNullOrWhiteSpace(titleEn)) return Result<Mission>.Fail("Title is required");
        if (budget <= 0) return Result<Mission>.Fail("Budget must be greater than 0");
        return Result<Mission>.Ok(new Mission(id, titleEn, budget));
    }

    // The status changes only through this method (private set): nobody can write "Banana".
    public Result<Mission> Publish()
    {
        if (Status != MissionStatus.Draft) return Result<Mission>.Fail("Only a draft mission can be published");
        Status = MissionStatus.Open;
        return Result<Mission>.Ok(this);
    }
}

public enum MissionStatus { Draft, Open, InProgress, Completed, Cancelled }

// A tiny result type: success with a value, or failure with a message.
// (The course later uses the Ardalis.Result package for the same idea.)
public record Result<T>(bool IsSuccess, T? Value, string? Error)
{
    public static Result<T> Ok(T value) => new(true, value, null);
    public static Result<T> Fail(string error) => new(false, default, error);
}

// S: the shape of the HTTP answer has its own home.
public record MissionResponse(int Id, string TitleEn, decimal Budget, string Status)
{
    public static MissionResponse From(Mission m) => new(m.Id, m.TitleEn, m.Budget, m.Status.ToString());
}

// I: small interfaces — the archive endpoint can only read.
public interface IMissionReader { Mission? Find(int id); }
public interface IMissionWriter { int NextId(); void Save(Mission mission); }

public class InMemoryMissions : IMissionReader, IMissionWriter
{
    private readonly List<Mission> missions =
    [
        Mission.Create(1, "Build a booking website", 2500m).Value!,
        Mission.Create(2, "Translate product brochure", 400m).Value!.Publish().Value!
    ];

    public Mission? Find(int id) => missions.FirstOrDefault(m => m.Id == id);
    public int NextId() => missions.Count + 1;
    public void Save(Mission mission) => missions.Add(mission);
}
