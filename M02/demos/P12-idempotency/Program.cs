// P12 - Idempotency: the same request sent twice must have ONE effect.
// Run: dotnet run

using Spectre.Console;

Console.OutputEncoding = System.Text.Encoding.UTF8;
if (Console.IsOutputRedirected) AnsiConsole.Profile.Width = 110;   // output sent to a file: long lines are not cut

Title("WITHOUT a key: the network was slow, the app sent the request again");
AnsiConsole.MarkupLine("   app ──request──► server   [grey](the answer is lost on the way back)[/]");
AnsiConsole.MarkupLine("   app ──[red]same request again[/]──► server");
AnsiConsole.WriteLine();
var plain = new ProposalService();
plain.Create(new CreateProposal(MissionId: 7, Price: 900m), idempotencyKey: null);
plain.Create(new CreateProposal(MissionId: 7, Price: 900m), idempotencyKey: null);
AnsiConsole.MarkupLine($"   [bold red]proposals saved: {plain.Count}[/]   [red]<- the freelancer applied twice[/]");

Title("WITH a key: the app sends the same key with both attempts");
AnsiConsole.MarkupLine("   app ──request + [yellow]key 3f2a-91c7[/]──► server: saved, key remembered");
AnsiConsole.MarkupLine("   app ──request + [yellow]key 3f2a-91c7[/]──► server: [green]key known, same answer, nothing saved[/]");
AnsiConsole.WriteLine();
var safe = new ProposalService();
string key = "3f2a-91c7";     // invented once by the app, for this click on the button
int firstId = safe.Create(new CreateProposal(MissionId: 7, Price: 900m), key);
int secondId = safe.Create(new CreateProposal(MissionId: 7, Price: 900m), key);
AnsiConsole.MarkupLine($"   [bold green]proposals saved: {safe.Count}[/]");
AnsiConsole.MarkupLine($"   both attempts received the same answer: proposal {firstId} and proposal {secondId}");

Title("A new click is a new key: a real second proposal is still possible");
safe.Create(new CreateProposal(MissionId: 8, Price: 500m), idempotencyKey: "77b0-4e12");
AnsiConsole.MarkupLine($"   [bold green]proposals saved: {safe.Count}[/]");

static void Title(string text)
{
    AnsiConsole.WriteLine();
    AnsiConsole.Write(new Rule("[bold]" + Markup.Escape(text) + "[/]").LeftJustified());
}

public record CreateProposal(int MissionId, decimal Price);

public class ProposalService
{
    private readonly List<CreateProposal> proposals = [];
    private readonly Dictionary<string, int> answersByKey = [];   // key already seen -> the answer given

    public int Count => proposals.Count;

    public int Create(CreateProposal command, string? idempotencyKey)
    {
        if (idempotencyKey is not null && answersByKey.TryGetValue(idempotencyKey, out int knownId))
        {
            AnsiConsole.MarkupLine($"   [yellow]key {idempotencyKey} already handled: nothing saved, same answer returned[/]");
            return knownId;
        }

        proposals.Add(command);
        int id = proposals.Count;
        AnsiConsole.MarkupLine($"   proposal {id} saved");

        if (idempotencyKey is not null) answersByKey[idempotencyKey] = id;
        return id;
    }
}
