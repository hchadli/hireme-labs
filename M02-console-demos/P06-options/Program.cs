// P06 - Options: configuration as a typed object, checked before it is used.
//       The example: the settings needed to send an e-mail.
// Run: dotnet run

using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut
System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.InvariantCulture;   // FluentValidation messages in English on every PC

Title("The settings, as written in appsettings.json");
var file = new Panel(new Markup(Markup.Escape(
    "\"Email\": {\n" +
    "  \"Host\":   \"smtp.hireme.test\",\n" +
    "  \"Port\":   587,\n" +
    "  \"Sender\": \"noreply@hireme.test\"\n" +
    "}"))).Header("[grey] appsettings.json [/]").BorderColor(Color.Grey);
AnsiConsole.Write(new Padder(file, new Padding(3, 0, 0, 0)));

Title("BEFORE: a text key, read where it is needed");
IConfiguration settings = BuildSettings(port: "587");
string? portText = settings["Email:Prot"];     // two letters swapped
AnsiConsole.MarkupLine("   " + Markup.Escape($"settings[\"Email:Prot\"] = {portText ?? "null"}") + "   [red]<- a typo: no error, just nothing[/]");
string? rightKey = settings["Email:Port"];
AnsiConsole.MarkupLine("   " + Markup.Escape($"settings[\"Email:Port\"] = \"{rightKey}\"") + "   [red]<- always a text: you convert it yourself, everywhere you read it[/]");

Title("AFTER: a typed object, filled by .NET");
AnsiConsole.MarkupLine("   appsettings.json ──[green]Bind[/]──► [bold]EmailOptions[/] ──[green]Validate[/]──► EmailSender");
AnsiConsole.WriteLine();
SendWelcomeEmail(port: "587");

Title("AFTER: a wrong value is refused, with a clear message");
SendWelcomeEmail(port: "70000");

Title("The same check, with the rules written in FluentValidation");
AnsiConsole.MarkupLine("   EmailOptions ──► [yellow]IValidateOptions[/] (a small bridge) ──► [bold]EmailOptionsValidator[/] (the rules)");
AnsiConsole.WriteLine();
var fluentServices = new ServiceCollection();
fluentServices.AddOptions<EmailOptions>().Bind(BuildSettings(port: "70000").GetSection("Email"));
fluentServices.AddSingleton<IValidator<EmailOptions>, EmailOptionsValidator>();
fluentServices.AddSingleton<IValidateOptions<EmailOptions>, FluentValidationBridge>();
using (var fluentProvider = fluentServices.BuildServiceProvider())
{
    try
    {
        _ = fluentProvider.GetRequiredService<IOptions<EmailOptions>>().Value;
    }
    catch (OptionsValidationException error)
    {
        AnsiConsole.MarkupLine("   [bold red]refused: " + Markup.Escape(error.Message) + "[/]");
    }
}

Title("Unit tests: no appsettings.json, no container");
// Test 1: the class that uses the options. Options.Create builds the IOptions by hand.
var testOptions = Options.Create(new EmailOptions { Host = "smtp.test", Port = 25, Sender = "test@hireme.test" });
var testSender = new EmailSender(testOptions);
Check("EmailSender_can_be_built_with_Options_Create", testSender is not null);

// Tests 2 and 3: the rules alone.
var validator = new EmailOptionsValidator();
Check("A_port_of_0_is_refused", !validator.Validate(new EmailOptions { Host = "smtp.test", Port = 0, Sender = "test@hireme.test" }).IsValid);
Check("Correct_settings_are_accepted", validator.Validate(testOptions.Value).IsValid);

Title("So: why a class, when appsettings.json already holds the values?");
var why = new Table().Border(TableBorder.Rounded)
    .AddColumn("").AddColumn("[red]settings[[\"Email:Port\"]][/]").AddColumn("[green]EmailOptions[/]")
    .AddRow("A typo in the name", "[red]null, no error[/]", "[green]does not compile[/]")
    .AddRow("The type", "[red]always a text[/]", "[green]int, bool, ...[/]")
    .AddRow("An absurd value", "[red]found when it is used[/]", "[green]refused when the app starts[/]")
    .AddRow("Where the names are", "[red]scattered in the code[/]", "[green]in one class[/]")
    .AddRow("In a unit test", "[red]build a configuration first[/]", "[green]Options.Create(...)[/]");
AnsiConsole.Write(new Padder(why, new Padding(3, 0, 0, 0)));
AnsiConsole.MarkupLine("   [bold]appsettings.json stays. What changes is how the code reads it.[/]");

static void Check(string test, bool passed) =>
    AnsiConsole.MarkupLine(passed ? $"   [bold green]GREEN[/]  {test}" : $"   [bold red]RED[/]    {test}");

static void SendWelcomeEmail(string port)
{
    var services = new ServiceCollection();
    services.AddOptions<EmailOptions>()
            .Bind(BuildSettings(port).GetSection("Email"))
            .Validate(email => email.Port is > 0 and < 65536,
                      "Email:Port must be between 1 and 65535.");
    services.AddSingleton<EmailSender>();

    using var provider = services.BuildServiceProvider();
    try
    {
        provider.GetRequiredService<EmailSender>().Send("amina@hireme.test", "Welcome to HireMe");
    }
    catch (OptionsValidationException error)
    {
        AnsiConsole.MarkupLine($"   [bold red]refused: {error.Message}[/]");
    }
}

// Plays the role of appsettings.json, so one run can show a good and a bad value.
static IConfiguration BuildSettings(string port) =>
    new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Email:Host"] = "smtp.hireme.test",
            ["Email:Port"] = port,
            ["Email:Sender"] = "noreply@hireme.test",
        })
        .Build();

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

// The same shape as the "Email" section of appsettings.json.
public class EmailOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; }
    public string Sender { get; set; } = "";
}

// The class that needs the settings asks for them in its constructor.
public class EmailSender(IOptions<EmailOptions> options)
{
    public void Send(string to, string subject)
    {
        EmailOptions email = options.Value;
        AnsiConsole.MarkupLine($"   [green]email.Port = {email.Port}[/]   (an int, not a text)");
        AnsiConsole.MarkupLine($"   [green]\"{subject}\" sent to {to} through {email.Host}:{email.Port}, from {email.Sender}[/]");
    }
}

// The rules, written with FluentValidation: one line per rule.
public class EmailOptionsValidator : AbstractValidator<EmailOptions>
{
    public EmailOptionsValidator()
    {
        RuleFor(email => email.Host).NotEmpty();
        RuleFor(email => email.Port).InclusiveBetween(1, 65535);
        RuleFor(email => email.Sender).EmailAddress();
    }
}

// The bridge: .NET asks "are these options valid?", and we let FluentValidation answer.
public class FluentValidationBridge(IValidator<EmailOptions> validator) : IValidateOptions<EmailOptions>
{
    public ValidateOptionsResult Validate(string? name, EmailOptions options)
    {
        var result = validator.Validate(options);
        if (result.IsValid) return ValidateOptionsResult.Success;

        return ValidateOptionsResult.Fail(result.Errors.Select(error => error.ErrorMessage));
    }
}
