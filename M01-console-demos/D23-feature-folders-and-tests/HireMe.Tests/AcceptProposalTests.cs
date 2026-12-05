using System.Net;
using Ardalis.Result;
using HireMe.Api.Data;
using HireMe.Api.Features.Proposals;

namespace HireMe.Tests;

public class AcceptProposalHandlerTests
{
    [Fact]
    public async Task Second_accept_is_a_conflict_and_sends_no_email()
    {
        var email = new FakeEmailSender();
        var handler = new AcceptProposalHandler(TestDb.Seeded(), email);
        var result = await handler.HandleAsync(missionId: 1, proposalId: 2, CancellationToken.None);
        Assert.Equal(ResultStatus.Conflict, result.Status);
        Assert.Empty(email.Sent);
    }

    [Fact]
    public async Task First_accept_succeeds_and_sends_one_email()
    {
        var email = new FakeEmailSender();
        var handler = new AcceptProposalHandler(TestDb.Seeded(), email);
        var result = await handler.HandleAsync(missionId: 2, proposalId: 3, CancellationToken.None);
        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.Equal(ProposalStatus.Accepted, result.Value.Status);
        var sent = Assert.Single(email.Sent);
        Assert.Equal("jonas@freelancers.example", sent.To);
    }
}

public class AcceptProposalHttpTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Second_accept_returns_409_over_http()
    {
        var client = factory.CreateClient();
        var response = await client.PostAsync("/v1/missions/1/proposals/2/accept", null);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
