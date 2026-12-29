// S: MissionPublisher only coordinates; each detail lives behind an abstraction.
// D: everything it needs is handed in through the constructor.
public class MissionPublisher(
    IMissionReader missions,
    IEnumerable<INotificationChannel> channels,
    IPublicationLog log,
    IClock clock)
{
    public PublishResult Publish(int id, string clientEmail, string channelName)
    {
        var mission = missions.Find(id);
        if (mission is null) return PublishResult.NotFound();

        var published = mission.Publish();
        if (!published.IsSuccess) return PublishResult.Rejected(published.Error!);

        log.Record(clock.Now, mission);

        // O: a new channel is a new class; this method never changes.
        var channel = channels.FirstOrDefault(c => c.Name == channelName);
        channel?.Send(clientEmail, $"Mission {mission.Id} is now open");

        return PublishResult.Published(mission);
    }
}

public enum PublishStatus { Published, NotFound, Rejected }

public record PublishResult(PublishStatus Status, Mission? Mission, string? Error)
{
    public static PublishResult Published(Mission m) => new(PublishStatus.Published, m, null);
    public static PublishResult NotFound() => new(PublishStatus.NotFound, null, null);
    public static PublishResult Rejected(string error) => new(PublishStatus.Rejected, null, error);
}

// L: every channel keeps the same promise — Send delivers (here: writes to the console).
public interface INotificationChannel
{
    string Name { get; }
    void Send(string to, string message);
}

public class EmailChannel : INotificationChannel
{
    public string Name => "email";
    public void Send(string to, string message) => Console.WriteLine($"[email] to {to}: {message}");
}

public class SmsChannel : INotificationChannel
{
    public string Name => "sms";
    public void Send(string to, string message) => Console.WriteLine($"[sms] to {to}: {message}");
}

public interface IClock { DateTime Now { get; } }
public class SystemClock : IClock { public DateTime Now => DateTime.Now; }

public interface IPublicationLog { void Record(DateTime at, Mission mission); }
public class FilePublicationLog : IPublicationLog
{
    public void Record(DateTime at, Mission mission) =>
        File.AppendAllText("missions.log", $"{at:O};{mission.Id};{mission.Status}{Environment.NewLine}");
}
