// P14 - A queue between two services: the sender does not wait for the receiver.
// Run: dotnet run

using System.Diagnostics;
using System.Threading.Channels;
using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

const int Proposals = 20;

Title("WITHOUT a queue: the sender calls the slow service and waits each time");
AnsiConsole.MarkupLine("   sender ──[red]call, wait, call, wait...[/]──► slow e-mail service");
var watch = Stopwatch.StartNew();
for (int number = 1; number <= Proposals; number++) await SendEmailAsync(number);
AnsiConsole.MarkupLine($"   [bold red]the sender was busy for about {Rounded(watch)} ms[/]");

Title("WITH a queue: the sender drops the messages and leaves");
AnsiConsole.MarkupLine("   sender ──[green]20 messages, at once[/]──► [yellow]▐ queue ▌[/] ──[green]one at a time[/]──► slow e-mail service");
var queue = Channel.CreateUnbounded<int>();      // in memory here; Azure Service Bus on Azure

int handled = 0;
Task receiver = Task.Run(async () =>
{
    await foreach (int number in queue.Reader.ReadAllAsync())
    {
        await SendEmailAsync(number);
        handled++;
    }
});

watch.Restart();
for (int number = 1; number <= Proposals; number++) await queue.Writer.WriteAsync(number);
queue.Writer.Complete();
AnsiConsole.MarkupLine($"   [bold green]the sender was busy for less than 50 ms: {watch.ElapsedMilliseconds < 50}[/]");
AnsiConsole.MarkupLine($"   handled so far: {handled} of {Proposals}   [yellow]<- the receiver is still working[/]");

await receiver;
AnsiConsole.MarkupLine($"   the receiver finished after about {Rounded(watch)} ms");
AnsiConsole.MarkupLine($"   [bold green]handled: {handled} of {Proposals}, lost: {Proposals - handled}[/]");

// Plays the role of a slow service: 50 ms per e-mail.
static Task SendEmailAsync(int number) => Task.Delay(50);

// Rounded to the second, so the output is the same on every PC.
static long Rounded(Stopwatch watch) => (long)Math.Round(watch.ElapsedMilliseconds / 1000.0) * 1000;

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}
