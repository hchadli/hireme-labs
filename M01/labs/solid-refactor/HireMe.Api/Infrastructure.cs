/// <summary>A mission posted by a Client. Status is Draft, Open, InProgress, Completed or Cancelled.</summary>
public class Mission
{
    public int Id { get; set; }
    public string TitleEn { get; set; } = "";
    public decimal Budget { get; set; }
    public string Status { get; set; } = "Draft";
}

/// <summary>In-memory data, so the lab runs without a database.</summary>
public static class Database
{
    public static List<Mission> Missions { get; } =
    [
        new Mission { Id = 1, TitleEn = "Build a booking website", Budget = 2500m, Status = "Draft" },
        new Mission { Id = 2, TitleEn = "Translate product brochure", Budget = 400m, Status = "Open" }
    ];
}

/// <summary>Sends an email (writes it to the console for the lab).</summary>
public class EmailNotifier
{
    public void Send(string to, string message) => Console.WriteLine($"[email] to {to}: {message}");
}

/// <summary>Sends an SMS (writes it to the console for the lab).</summary>
public class SmsNotifier
{
    public void Send(string to, string message) => Console.WriteLine($"[sms] to {to}: {message}");
}

/// <summary>Everything the application can do with stored missions.</summary>
public interface IMissionRepository
{
    Mission? GetById(int id);
    List<Mission> GetAll();
    List<Mission> GetOpen();
    void Save(Mission mission);
    void Delete(int id);
    void ExportToCsv(string path);
    void SendWeeklyReport(string email);
}

/// <summary>Old missions, kept for history. The archive is read-only.</summary>
public class ArchiveRepository : IMissionRepository
{
    public Mission? GetById(int id) => Database.Missions.FirstOrDefault(m => m.Id == id);
    public List<Mission> GetAll() => Database.Missions;
    public List<Mission> GetOpen() => Database.Missions.Where(m => m.Status == "Open").ToList();
    public void Save(Mission mission) => throw new NotSupportedException("The archive is read-only");
    public void Delete(int id) => throw new NotSupportedException("The archive is read-only");
    public void ExportToCsv(string path) => throw new NotImplementedException();
    public void SendWeeklyReport(string email) => throw new NotImplementedException();
}
