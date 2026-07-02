using EmailCapturePro.Application.DTOs;

namespace EmailCapturePro.Application.Abstractions;

public interface IEmailConnector
{
    Task<IEnumerable<EmailMessageDto>> FetchNewEmailsAsync(MailboxConfigurationDto config, CancellationToken cancellationToken);
    Task MarkAsProcessedAsync(string messageId, MailboxConfigurationDto config, CancellationToken cancellationToken);
    Task<ConnectionTestResult> TestConnectionAsync(MailboxConfigurationDto config, CancellationToken cancellationToken);
}

public record ConnectionTestResult(bool Success, string Message, int? UnreadCount = null);
