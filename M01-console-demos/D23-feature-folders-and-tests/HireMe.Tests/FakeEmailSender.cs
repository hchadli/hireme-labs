using HireMe.Api.Common;

namespace HireMe.Tests;

/// <summary>Sends nothing: it only remembers what it was asked to send.</summary>
public class FakeEmailSender : IEmailSender
{
    public List<(string To, string Subject, string Body)> Sent { get; } = [];

    public Task SendAsync(string to, string subject, string body, CancellationToken ct)
    {
        Sent.Add((to, subject, body));
        return Task.CompletedTask;
    }
}
