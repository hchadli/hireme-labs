// P05 - The Mediator package: the same idea as P04, generated for you,
//       plus a pipeline that runs around every handler.
// Run: dotnet run

using System.Diagnostics;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

var services = new ServiceCollection();
services.AddSingleton(new List<string> { "Logo redesign", "Booking website" });
services.AddMediator();                                                          // finds every handler at build time
services.AddSingleton(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>)); // runs around every handler

using var provider = services.BuildServiceProvider();
var mediator = provider.GetRequiredService<IMediator>();

Title("The path of every message");
AnsiConsole.MarkupLine("   Send(message) ──► [yellow]LoggingBehavior: before[/] ──► [green]the handler[/] ──► [yellow]LoggingBehavior: after[/] ──► answer");

Title("A query");
List<string> titles = await mediator.Send(new GetMissions());
AnsiConsole.MarkupLine($"   [green]answer: {string.Join(", ", titles)}[/]");

Title("A command");
int count = await mediator.Send(new CreateMission("Mobile app"));
AnsiConsole.MarkupLine($"   [green]answer: {count} missions now[/]");

Title("What you did not write");
AnsiConsole.MarkupLine("   Nobody registered the two handlers by hand, and neither handler writes a log:");
AnsiConsole.MarkupLine("   [bold]the package found them, and the pipeline logged both.[/]");

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

public record GetMissions : IQuery<List<string>>;
public record CreateMission(string Title) : ICommand<int>;

public class GetMissionsHandler(List<string> store) : IQueryHandler<GetMissions, List<string>>
{
    public ValueTask<List<string>> Handle(GetMissions query, CancellationToken cancellationToken) =>
        ValueTask.FromResult(store.ToList());
}

public class CreateMissionHandler(List<string> store) : ICommandHandler<CreateMission, int>
{
    public ValueTask<int> Handle(CreateMission command, CancellationToken cancellationToken)
    {
        store.Add(command.Title);
        return ValueTask.FromResult(store.Count);
    }
}

// Written once, applied to every query and every command.
public class LoggingBehavior<TMessage, TResponse> : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    public async ValueTask<TResponse> Handle(
        TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken)
    {
        Log($"   [log] start {typeof(TMessage).Name}");
        var watch = Stopwatch.StartNew();

        TResponse response = await next(message, cancellationToken);   // the real handler runs here

        Log($"   [log] end   {typeof(TMessage).Name} in {watch.ElapsedMilliseconds} ms");
        return response;
    }

    // Same text as Console.WriteLine, in yellow.
    private static void Log(string line) => AnsiConsole.MarkupLine("[yellow]" + Markup.Escape(line) + "[/]");
}
