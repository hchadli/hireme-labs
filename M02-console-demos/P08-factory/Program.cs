// P08 - Factory: one place decides which object to create.
// Run: dotnet run

using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

Title("BEFORE: every caller decides, with its own 'if'");
AnsiConsole.MarkupLine("   [red]the same choice (e-mail or SMS?) is written in 3 places: proposals, payments, reviews[/]");

Title("AFTER: the callers ask the factory");
AnsiConsole.MarkupLine("   proposals, payments, reviews ──► [bold yellow]factory.Create(channel)[/] ──► [green]EmailSender[/] or [green]SmsSender[/]");
AnsiConsole.WriteLine();
var factory = new NotificationSenderFactory();

var freelancers = new[]
{
    new Freelancer("Amina", Channel.Email, "amina@hireme.test"),
    new Freelancer("Lucas", Channel.Sms, "+32 470 00 00 00"),
};

foreach (var freelancer in freelancers)
{
    INotificationSender sender = factory.Create(freelancer.PreferredChannel);
    sender.Send(freelancer.Contact, "You have a new proposal.");
}

Title("A channel the factory does not know");
try
{
    factory.Create(Channel.Push);
}
catch (NotSupportedException error)
{
    AnsiConsole.MarkupLine($"   [bold red]{error.Message}[/]");
}

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

public enum Channel { Email, Sms, Push }

public record Freelancer(string Name, Channel PreferredChannel, string Contact);

public interface INotificationSender
{
    void Send(string to, string message);
}

public class EmailSender : INotificationSender
{
    public void Send(string to, string message) => AnsiConsole.MarkupLine($"   [green]e-mail to {to}: {message}[/]");
}

public class SmsSender : INotificationSender
{
    public void Send(string to, string message) => AnsiConsole.MarkupLine($"   [blue]SMS to {to}: {message}[/]");
}

// The only class that knows which sender exists for which channel.
public class NotificationSenderFactory
{
    public INotificationSender Create(Channel channel) => channel switch
    {
        Channel.Email => new EmailSender(),
        Channel.Sms => new SmsSender(),
        _ => throw new NotSupportedException($"No sender for the channel {channel}."),
    };
}
