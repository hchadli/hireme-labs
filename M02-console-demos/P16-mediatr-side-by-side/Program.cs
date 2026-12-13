// P16 - MediatR: the library you will meet in many existing projects.
//       The same query and the same logging pipeline as demo P05, written with MediatR.
// Run: dotnet run

using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

var services = new ServiceCollection();
services.AddSingleton(new List<string> { "Logo redesign", "Booking website" });
services.AddLogging();
services.AddMediatR(setup =>
{
    setup.RegisterServicesFromAssemblyContaining<GetMissions>();   // finds the handlers when the app starts
    setup.AddOpenBehavior(typeof(LoggingBehavior<,>));             // runs around every handler
});

using var provider = services.BuildServiceProvider();
var mediator = provider.GetRequiredService<IMediator>();

Title("A query");
List<string> titles = await mediator.Send(new GetMissions());
AnsiConsole.MarkupLine($"   [green]answer: {string.Join(", ", titles)}[/]");

Title("A command");
int count = await mediator.Send(new CreateMission("Mobile app"));
AnsiConsole.MarkupLine($"   [green]answer: {count} missions now[/]");

Title("Same idea as P05, other words");
var words = new Table().Border(TableBorder.Rounded)
    .AddColumn("").AddColumn("[bold]MediatR[/]").AddColumn("[bold]Mediator[/] (this course)")
    .AddRow("The message", Markup.Escape("IRequest<T> for everything"), Markup.Escape("IQuery<T> or ICommand<T>"))
    .AddRow("The handler returns", Markup.Escape("Task<T>"), Markup.Escape("ValueTask<T>"))
    .AddRow("Handlers are found", "[yellow]when the app starts[/]", "[green]while it compiles[/]");
AnsiConsole.Write(new Padder(words, new Padding(3, 0, 0, 0)));

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

// MediatR has one word for both: a "request". Nothing says which one changes data.
public record GetMissions : IRequest<List<string>>;
public record CreateMission(string Title) : IRequest<int>;

public class GetMissionsHandler(List<string> store) : IRequestHandler<GetMissions, List<string>>
{
    public Task<List<string>> Handle(GetMissions request, CancellationToken cancellationToken) =>
        Task.FromResult(store.ToList());
}

public class CreateMissionHandler(List<string> store) : IRequestHandler<CreateMission, int>
{
    public Task<int> Handle(CreateMission request, CancellationToken cancellationToken)
    {
        store.Add(request.Title);
        return Task.FromResult(store.Count);
    }
}

// Written once, applied to every request.
public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        Log($"   [log] start {typeof(TRequest).Name}");

        TResponse response = await next();   // the real handler runs here

        Log($"   [log] end   {typeof(TRequest).Name}");
        return response;
    }

    // Same text as Console.WriteLine, in yellow.
    private static void Log(string line) => AnsiConsole.MarkupLine("[yellow]" + Markup.Escape(line) + "[/]");
}
