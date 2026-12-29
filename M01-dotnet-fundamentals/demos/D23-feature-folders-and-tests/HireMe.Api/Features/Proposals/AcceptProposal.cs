using Ardalis.Result;
using HireMe.Api.Common;
using HireMe.Api.Data;
using Microsoft.EntityFrameworkCore;
using IResult = Microsoft.AspNetCore.Http.IResult; // Ardalis.Result also declares an IResult

namespace HireMe.Api.Features.Proposals;

public record AcceptedProposalResponse(int ProposalId, int MissionId, ProposalStatus Status);

public class AcceptProposalHandler(HireMeDbContext db, IEmailSender email)
{
    public async Task<Result<AcceptedProposalResponse>> HandleAsync(
        int missionId, int proposalId, CancellationToken ct)
    {
        var proposal = await db.Proposals.Include(p => p.Freelancer)
            .SingleOrDefaultAsync(p => p.Id == proposalId && p.MissionId == missionId, ct);
        if (proposal is null)
            return Result.NotFound($"Proposal {proposalId} not found for mission {missionId}");

        var alreadyAccepted = await db.Proposals.AnyAsync(
            p => p.MissionId == missionId && p.Status == ProposalStatus.Accepted, ct);
        if (alreadyAccepted)
            return Result.Conflict("Mission already has an accepted proposal");

        proposal.Status = ProposalStatus.Accepted;
        await db.SaveChangesAsync(ct);

        await email.SendAsync(proposal.Freelancer.Email, "Your proposal was accepted",
            $"Proposal {proposal.Id} for mission {missionId} was accepted.", ct);
        return new AcceptedProposalResponse(proposal.Id, missionId, proposal.Status);
    }
}

public static class AcceptProposalEndpoint
{
    public static void MapAcceptProposal(this IEndpointRouteBuilder app) =>
        app.MapPost("/v1/missions/{missionId:int}/proposals/{proposalId:int}/accept", AcceptAsync);

    private static async Task<IResult> AcceptAsync(
        int missionId, int proposalId, AcceptProposalHandler handler, CancellationToken ct)
    {
        var result = await handler.HandleAsync(missionId, proposalId, ct);
        return result.Status switch
        {
            ResultStatus.Ok       => Results.Ok(result.Value),
            ResultStatus.Conflict => Results.Problem(statusCode: 409, detail: result.Errors.First()),
            ResultStatus.NotFound => Results.Problem(statusCode: 404, detail: result.Errors.First()),
            _                     => Results.Problem(statusCode: 500),
        };
    }
}
