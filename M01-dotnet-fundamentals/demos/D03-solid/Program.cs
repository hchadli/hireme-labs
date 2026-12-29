// Demo D03: the five SOLID letters, each one with the classes shown on its slide.
using System.Net.Mail;


// S: one class, one reason to change
Console.WriteLine("S: three classes, three jobs");
var mission = new Mission(1, "Build a booking website", 2500m);
Console.WriteLine($"MissionValidator.IsValid: {new MissionValidator().IsValid(mission)}");
new MissionStore().Save(mission);
new MissionMailer().SendPublished(mission);

// O, without the rule: every new channel reopens the same method
Console.WriteLine("O, without the rule: one method, reopened for every new channel");
var reopened = new NotifierWithIfElse();
foreach (var channel in new[] { "email", "sms", "telegram" })
{
    try
    {
        reopened.Notify(channel, "client@acme.example", "Mission 42 is open");
    }
    catch (NotSupportedException ex)
    {
        Console.WriteLine($"{ex.GetType().Name}: {ex.Message}");
    }
}

// O, with the rule: a new channel is a new class, Notifier is not edited
Console.WriteLine("O: SmsChannel was added, Notifier did not change");
INotificationChannel[] channels = [new EmailChannel(), new SmsChannel()];
var notifier = new Notifier(channels);
notifier.Notify("client@acme.example", "Mission 42 is open");

// L: every IEmailSender must keep the promise "SendAsync sends (or records)"
Console.WriteLine("L: both classes compile, only one keeps the promise");
IEmailSender[] senders = [new FakeEmailSender(), new BrokenEmailSender()];
foreach (var sender in senders)
{
    try
    {
        await sender.SendAsync("client@acme.example", "Mission published");
        Console.WriteLine($"{sender.GetType().Name}: ok");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"{sender.GetType().Name}: {ex.GetType().Name}");
    }
}

// L, the classic example (left): an ostrich is a bird, and Bird promised to fly
Console.WriteLine("L, birds: every Bird promises to fly, the ostrich cannot");
Bird[] flock = [new Sparrow(), new Ostrich()];
foreach (var bird in flock)
{
    try
    {
        Console.WriteLine($"{bird.GetType().Name}: {bird.Fly()}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"{bird.GetType().Name}: {ex.GetType().Name}");
    }
}

// L, the fix (right): Bird no longer promises to fly; only the birds that can say so
Console.WriteLine("L, birds fixed: only the birds that can fly promise it");
Fixed.Bird[] fixedFlock = [new Fixed.Sparrow(), new Fixed.Ostrich()];
foreach (var bird in fixedFlock)
{
    var what = bird is Fixed.ICanFly flyer ? flyer.Fly() : "is not asked to fly";
    Console.WriteLine($"{bird.GetType().Name}: {what}");
}

// I: the list page only receives IMissionReader, so it cannot write
Console.WriteLine("I: the list page receives a reader, it has no Save method");
IMissionReader reader = new InMemoryMissions();
Console.WriteLine($"reader.Find(1): {reader.Find(1)?.TitleEn}");
Console.WriteLine($"methods on IMissionReader: {string.Join(", ", typeof(IMissionReader).GetMethods().Select(m => m.Name))}");

// D, without the rule (left): the class builds its own mail client
Console.WriteLine("D, without the rule: the class builds its own mail client");
try
{
    new WeldedMissionPublisher().Publish(mission);
    Console.WriteLine("email sent");
}
catch (SmtpException ex)
{
    Console.WriteLine($"{ex.GetType().Name}: {ex.Message}");
}
Console.WriteLine("no mail server here, so this class cannot even be tried");

// D, with the rule (right): the class receives its e-mail sender
Console.WriteLine("D: MissionPublisher receives its sender. In a test, a fake one:");
var fake = new FakeEmailSender();
var publisher = new MissionPublisher(fake);
await publisher.PublishAsync(mission);
Console.WriteLine($"emails recorded: {fake.Sent.Count}");
Console.WriteLine("D: the same class, another sender plugged in, not one line changed:");
await new MissionPublisher(new ConsoleEmailSender()).PublishAsync(mission);

public record Mission(int Id, string TitleEn, decimal Budget);

// ── On the slide: S, one class per job ──
public class MissionValidator { public bool IsValid(Mission m) => m.Budget > 0; }
public class MissionStore { public void Save(Mission m) { /* SQL lives here */ } }
public class MissionMailer { public void SendPublished(Mission m) { /* email lives here */ } }

// ── On the slide: O, the version that breaks Open/Closed ──
public class NotifierWithIfElse
{
    public void Notify(string channel, string to, string message)
    {
        if (channel == "email")
            Console.WriteLine($"Email to {to}: {message}");
        else if (channel == "sms")                               // added later: method reopened
            Console.WriteLine($"SMS to {to}: {message}");
        else if (channel == "whatsapp")                          // added later: reopened again
            Console.WriteLine($"WhatsApp to {to}: {message}");
        else
            throw new NotSupportedException($"unknown channel '{channel}'");
    }
}

// ── On the slide: O, with the rule ──
public interface INotificationChannel { void Send(string to, string message); }
public class EmailChannel : INotificationChannel
{
    public void Send(string to, string message) => Console.WriteLine($"Email to {to}: {message}");
}
public class SmsChannel : INotificationChannel   // added later — nothing else changed
{
    public void Send(string to, string message) => Console.WriteLine($"SMS to {to}: {message}");
}
public class Notifier(IEnumerable<INotificationChannel> channels)   // never reopened
{
    public void Notify(string to, string message)
    {
        foreach (var channel in channels) channel.Send(to, message);
    }
}

// ── On the slide: L, e-mail senders ──
public interface IEmailSender { Task SendAsync(string to, string subject); }
public class FakeEmailSender : IEmailSender           // keeps the promise
{
    public List<string> Sent { get; } = [];
    public Task SendAsync(string to, string subject) { Sent.Add(to); return Task.CompletedTask; }
}
public class BrokenEmailSender : IEmailSender         // breaks the promise
{
    public Task SendAsync(string to, string subject) => throw new NotSupportedException();
}

// ── On the slide: L, birds, left: every Bird promises to fly ──
public class Bird
{
    public virtual string Fly() => "flies";
}
public class Sparrow : Bird { }
public class Ostrich : Bird                           // an ostrich IS a bird...
{
    public override string Fly() =>                   // ...but it cannot keep the promise
        throw new NotSupportedException();
}

// ── On the slide: L, birds, right: promise only what every bird can do ──
namespace Fixed
{
    public class Bird { }
    public interface ICanFly { string Fly(); }
    public class Sparrow : Bird, ICanFly
    {
        public string Fly() => "flies";
    }
    public class Ostrich : Bird { }                   // no Fly: nobody can ask it to
}

// ── On the slide: I, small interfaces ──
public interface IMissionReader { Mission? Find(int id); }
public interface IMissionWriter { void Save(Mission mission); }
public class InMemoryMissions : IMissionReader, IMissionWriter
{
    private readonly List<Mission> missions = [new(1, "Build a booking website", 2500m)];
    public Mission? Find(int id) => missions.FirstOrDefault(m => m.Id == id);
    public void Save(Mission mission) => missions.Add(mission);
}

// ── On the slide: D, left: welded ──
public class WeldedMissionPublisher
{
    private readonly SmtpClient smtp = new("smtp.hireme.test") { Timeout = 3000 };   // built here: nobody can replace it

    public void Publish(Mission mission) =>
        smtp.Send("noreply@hireme.test", "client@acme.example", $"Mission {mission.Id} published", "");
}

public class ConsoleEmailSender : IEmailSender
{
    public Task SendAsync(string to, string subject)
    {
        Console.WriteLine($"Email to {to}: {subject}");
        return Task.CompletedTask;
    }
}

// ── On the slide: D, right: plugged ──
public class MissionPublisher(IEmailSender email)
{
    public Task PublishAsync(Mission mission) =>
        email.SendAsync("client@acme.example", $"Mission {mission.Id} published");
}
