// layer: Application service
using Microsoft.EntityFrameworkCore;

namespace HireMe.Api;

public class MissionNotifier(HireMeDbContext db, IEmailSender email)
{
    public async Task NotifyPublishedAsync(int missionId, CancellationToken ct)
    {
        Console.WriteLine($"[evidence] notifier DbContext {db.ContextId.InstanceId}");

        var mission = await db.Missions.SingleAsync(m => m.Id == missionId, ct);
        var client = await db.Clients.SingleAsync(c => c.Id == mission.ClientId, ct);

        await email.SendAsync(client.Email, "Mission published", mission.TitleEn, ct);
    }
}

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct);
}

public class ConsoleEmailSender : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken ct)
    {
        Console.WriteLine($"[evidence] email to {to}: {subject} ({body})");   // no real SMTP in the demo
        return Task.CompletedTask;
    }
}
