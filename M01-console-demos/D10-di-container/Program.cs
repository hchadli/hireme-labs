// Demo D10: the .NET container builds the objects for you.
// Every constructor prints a line, so you can see who is built, when, and in which order.
using Microsoft.Extensions.DependencyInjection;

// 1. Register: "when someone asks for X, build Y". Nothing is built yet.
var services = new ServiceCollection();
services.AddSingleton<IEmailSender, ConsoleEmailSender>();
services.AddScoped<MissionStore>();
services.AddScoped<MissionNotifier>();

using var container = services.BuildServiceProvider();
Console.WriteLine("1. registered 3 recipes, nothing built yet");

// 2. Ask: one scope stands for one HTTP request.
Console.WriteLine("2. first request asks for a MissionNotifier");
using (var request = container.CreateScope())
{
    var notifier = request.ServiceProvider.GetRequiredService<MissionNotifier>();
    notifier.NotifyPublished(1);
}

// 3. Ask again: the scoped objects are rebuilt, the singleton is reused.
Console.WriteLine("3. second request asks for a MissionNotifier");
using (var request = container.CreateScope())
{
    var notifier = request.ServiceProvider.GetRequiredService<MissionNotifier>();
    notifier.NotifyPublished(2);
}

// 4. Forget the IEmailSender line: the container says what is missing and who asked for it.
Console.WriteLine("4. same request, without the IEmailSender line");
var incomplete = new ServiceCollection();
incomplete.AddScoped<MissionStore>();
incomplete.AddScoped<MissionNotifier>();

using (var broken = incomplete.BuildServiceProvider())
using (var request = broken.CreateScope())
{
    try
    {
        request.ServiceProvider.GetRequiredService<MissionNotifier>();
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine($"   {ex.GetType().Name}: {ex.Message}");
    }
}

// 5. Change one registration line: MissionNotifier is not touched.
Console.WriteLine("5. one line changed: FakeEmailSender instead of ConsoleEmailSender");
var forTests = new ServiceCollection();
forTests.AddSingleton<IEmailSender, FakeEmailSender>();
forTests.AddScoped<MissionStore>();
forTests.AddScoped<MissionNotifier>();

using (var test = forTests.BuildServiceProvider())
using (var request = test.CreateScope())
{
    request.ServiceProvider.GetRequiredService<MissionNotifier>().NotifyPublished(1);
}

public interface IEmailSender
{
    void Send(string to, string subject);
}

public class ConsoleEmailSender : IEmailSender
{
    public ConsoleEmailSender() => Console.WriteLine("   new ConsoleEmailSender");

    public void Send(string to, string subject) => Console.WriteLine($"   email to {to}: {subject}");
}

public class FakeEmailSender : IEmailSender
{
    public FakeEmailSender() => Console.WriteLine("   new FakeEmailSender");

    public void Send(string to, string subject) => Console.WriteLine($"   fake: nothing sent to {to}");
}

// Stands in for HireMeDbContext: this demo has no database.
public class MissionStore
{
    public MissionStore() => Console.WriteLine("   new MissionStore");

    public string ClientEmailOf(int missionId) => $"client{missionId}@acme.example";
}

// Asks through its constructor. It never writes "new".
public class MissionNotifier(MissionStore store, IEmailSender email)
{
    public void NotifyPublished(int missionId)
    {
        Console.WriteLine("   MissionNotifier received both, now it works");
        email.Send(store.ClientEmailOf(missionId), "Mission published");
    }
}
