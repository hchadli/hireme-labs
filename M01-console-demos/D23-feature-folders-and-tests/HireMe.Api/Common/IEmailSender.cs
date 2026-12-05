namespace HireMe.Api.Common;

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct);
}

/// <summary>Writes the message to the application log instead of talking to an SMTP server.</summary>
public class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken ct)
    {
        logger.LogInformation("Email to {To}: {Subject} | {Body}", to, subject, body);
        return Task.CompletedTask;
    }
}
