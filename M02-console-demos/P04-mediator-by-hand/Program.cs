// P04 - A mediator written by hand: you send a message, it finds the handler.
// Run: dotnet run

using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

var store = new List<string> { "Logo redesign", "Booking website" };

Title("BEFORE: the endpoint must know every handler");
var getMissionsHandler = new GetMissionsHandler(store);
var createMissionHandler = new CreateMissionHandler(store);
AnsiConsole.MarkupLine("   endpoint ──► [red]GetMissionsHandler[/]");
AnsiConsole.MarkupLine("   endpoint ──► [red]CreateMissionHandler[/]");
AnsiConsole.MarkupLine("   [red]the endpoint holds 2 handlers today; with 30 use cases it would hold 30[/]");

Title("AFTER: the endpoint knows one object, the mediator");
AnsiConsole.MarkupLine("   endpoint ──[green]Send(message)[/]──► [bold green]mediator[/] ──► the handler of that message");
AnsiConsole.WriteLine();

var mediator = new SimpleMediator();
mediator.Register<GetMissions>(message => getMissionsHandler.Handle(message));
mediator.Register<CreateMission>(message => createMissionHandler.Handle(message));

var titles = (List<string>)mediator.Send(new GetMissions());
AnsiConsole.MarkupLine($"   [green]answer: {string.Join(", ", titles)}[/]");

var count = (int)mediator.Send(new CreateMission("Mobile app"));
AnsiConsole.MarkupLine($"   [green]answer: {count} missions now[/]");

Title("A message nobody handles");
try
{
    mediator.Send(new CancelMission(1));
}
catch (InvalidOperationException error)
{
    AnsiConsole.MarkupLine($"   [bold red]{error.Message}[/]");
}

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

public record GetMissions;
public record CreateMission(string Title);
public record CancelMission(int Id);

public class GetMissionsHandler(List<string> store)
{
    public List<string> Handle(GetMissions query) => store.ToList();
}

public class CreateMissionHandler(List<string> store)
{
    public int Handle(CreateMission command)
    {
        store.Add(command.Title);
        return store.Count;
    }
}

// The whole mediator: a list of "for this kind of message, call this handler".
public class SimpleMediator
{
    private readonly Dictionary<Type, Func<object, object>> handlers = new();

    public void Register<TMessage>(Func<TMessage, object> handler) =>
        handlers[typeof(TMessage)] = message => handler((TMessage)message);

    public object Send(object message)
    {
        if (!handlers.TryGetValue(message.GetType(), out var handler))
            throw new InvalidOperationException($"No handler for {message.GetType().Name}");

        AnsiConsole.MarkupLine($"   [yellow]mediator: {message.GetType().Name} -> its handler[/]");
        return handler(message);
    }
}
