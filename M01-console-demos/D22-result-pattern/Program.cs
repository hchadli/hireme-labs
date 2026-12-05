// Demo D22: a mission that already has an accepted proposal is an expected failure, not a crash.
// The same request is sent to two versions of the handler: one throws, one returns a Result.
// Both run in Production, like on Azure. The program starts each version and sends the request itself.
using Ardalis.Result;

Console.WriteLine("1. the handler throws (naive version)");
await Run(useResult: false);
Console.WriteLine();
Console.WriteLine("2. the handler returns a Result");
await Run(useResult: true);

async Task Run(bool useResult)
{
    var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
    builder.WebHost.UseUrls("http://127.0.0.1:0");
    builder.Logging.ClearProviders();
    builder.Services.AddProblemDetails();
    builder.Services.AddSingleton<ProposalStore>();
    builder.Services.AddScoped<ThrowingAcceptProposalHandler>();
    builder.Services.AddScoped<AcceptProposalHandler>();
    var app = builder.Build();
    app.UseExceptionHandler();

    const string route = "/v1/missions/{missionId:int}/proposals/{proposalId:int}/accept";
    if (!useResult)
    {
        app.MapPost(route, (int missionId, int proposalId, ThrowingAcceptProposalHandler handler) =>
            Results.Ok(handler.Handle(missionId, proposalId)));
    }
    else
    {
        // The endpoint translates the Result into an HTTP status code.
        app.MapPost(route, (int missionId, int proposalId, AcceptProposalHandler handler) =>
        {
            var result = handler.Handle(missionId, proposalId);
            return result.Status switch
            {
                ResultStatus.Ok       => Results.Ok(result.Value),
                ResultStatus.Conflict => Results.Problem(statusCode: 409, detail: result.Errors.First()),
                ResultStatus.NotFound => Results.Problem(statusCode: 404, detail: result.Errors.First()),
                _                     => Results.Problem(statusCode: 500),
            };
        });
    }

    await app.StartAsync();
    using var http = new HttpClient { BaseAddress = new Uri(app.Urls.First()) };

    // Mission 1 already has an accepted proposal. Mission 2 has none.
    await Post(http, "/v1/missions/1/proposals/2/accept");
    await Post(http, "/v1/missions/2/proposals/3/accept");

    await app.StopAsync();
}

static async Task Post(HttpClient http, string path)
{
    var response = await http.PostAsync(path, null);
    Console.WriteLine($"   POST {path}");
    Console.WriteLine($"   HTTP/1.1 {(int)response.StatusCode} {response.ReasonPhrase}");
    Console.WriteLine("   " + await response.Content.ReadAsStringAsync());
}

public enum ProposalStatus { Submitted, Accepted }

public class Proposal
{
    public int Id { get; init; }
    public int MissionId { get; init; }
    public ProposalStatus Status { get; set; }
}

public record AcceptedProposalResponse(int ProposalId, int MissionId, string Status);

/// <summary>In-memory stand-in for the database.</summary>
public class ProposalStore
{
    public List<Proposal> Proposals { get; } =
    [
        new() { Id = 1, MissionId = 1, Status = ProposalStatus.Accepted },
        new() { Id = 2, MissionId = 1, Status = ProposalStatus.Submitted },
        new() { Id = 3, MissionId = 2, Status = ProposalStatus.Submitted },
    ];
}

// ── On the slide, first block: layer: Application handler (naive version) ──
public class ThrowingAcceptProposalHandler(ProposalStore store)
{
    public AcceptedProposalResponse Handle(int missionId, int proposalId)
    {
        var alreadyAccepted = store.Proposals.Any(
            p => p.MissionId == missionId && p.Status == ProposalStatus.Accepted);
        if (alreadyAccepted)
            throw new InvalidOperationException("already accepted");

        var proposal = store.Proposals.Single(p => p.Id == proposalId && p.MissionId == missionId);
        proposal.Status = ProposalStatus.Accepted;
        return new AcceptedProposalResponse(proposal.Id, missionId, proposal.Status.ToString());
    }
}

// ── On the slide, second block: layer: Application handler ──
public class AcceptProposalHandler(ProposalStore store)
{
    public Result<AcceptedProposalResponse> Handle(int missionId, int proposalId)
    {
        var proposal = store.Proposals.SingleOrDefault(p => p.Id == proposalId && p.MissionId == missionId);
        if (proposal is null)
            return Result.NotFound($"Proposal {proposalId} not found for mission {missionId}");

        var alreadyAccepted = store.Proposals.Any(
            p => p.MissionId == missionId && p.Status == ProposalStatus.Accepted);
        if (alreadyAccepted)
            return Result.Conflict("Mission already has an accepted proposal");

        proposal.Status = ProposalStatus.Accepted;
        return new AcceptedProposalResponse(proposal.Id, missionId, proposal.Status.ToString());
    }
}
