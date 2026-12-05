// Demo D07: a switch expression holds the whole mission life cycle.
Show(MissionStatus.Draft, "publish");
Show(MissionStatus.Open, "sign");
Show(MissionStatus.InProgress, "accept");
Show(MissionStatus.Open, "cancel");
Show(MissionStatus.Completed, "cancel");

static void Show(MissionStatus status, string action)
{
    try
    {
        Console.WriteLine($"{status} + {action}: {Mission.Next(status, action)}");
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine($"{status} + {action}: {ex.GetType().Name}: {ex.Message}");
    }
}

public enum MissionStatus { Draft, Open, InProgress, Completed, Cancelled }

public static class Mission
{
    public static MissionStatus Next(MissionStatus s, string action) => (s, action) switch
    {
        (MissionStatus.Draft, "publish")     => MissionStatus.Open,
        (MissionStatus.Open, "sign")         => MissionStatus.InProgress,
        (MissionStatus.InProgress, "accept") => MissionStatus.Completed,
        (MissionStatus.Open or MissionStatus.InProgress, "cancel") => MissionStatus.Cancelled,
        _ => throw new InvalidOperationException($"Cannot {action} a {s} mission")
    };
}
