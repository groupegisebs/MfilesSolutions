using EmailCapturePro.Application.Abstractions;
using EmailCapturePro.Application.DTOs;
using EmailCapturePro.Application.Services;
using EmailCapturePro.Domain.Enums;
using MailKit;
using Microsoft.Extensions.DependencyInjection;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace EmailCapturePro.Infrastructure.EmailConnectors;

public class ImapEmailConnector : IEmailConnector
{
    private readonly ILogger<ImapEmailConnector> _logger;

    public ImapEmailConnector(ILogger<ImapEmailConnector> logger) => _logger = logger;

    public async Task<IEnumerable<EmailMessageDto>> FetchNewEmailsAsync(MailboxConfigurationDto config, CancellationToken cancellationToken)
    {
        ValidateImapConfig(config);
        var messages = new List<EmailMessageDto>();

        using var client = new ImapClient();
        await ConnectAsync(client, config, cancellationToken);
        var inbox = client.Inbox;
        await inbox.OpenAsync(FolderAccess.ReadOnly, cancellationToken);

        SearchQuery query = SearchQuery.NotSeen;
        if (config.LastSyncDate.HasValue)
            query = query.And(SearchQuery.DeliveredAfter(config.LastSyncDate.Value.AddMinutes(-1)));

        var uids = await inbox.SearchAsync(query, cancellationToken);
        _logger.LogInformation("IMAP mailbox {Email} returned {Count} candidate messages", config.EmailAddress, uids.Count);

        foreach (var uid in uids.Take(50))
        {
            try
            {
                var message = await inbox.GetMessageAsync(uid, cancellationToken);
                var attachments = ExtractAttachments(message);
                if (attachments.Count == 0)
                    continue;

                messages.Add(new EmailMessageDto(
                    uid.ToString(),
                    message.Subject ?? string.Empty,
                    message.From.Mailboxes.FirstOrDefault()?.Address ?? string.Empty,
                    message.From.Mailboxes.FirstOrDefault()?.Name ?? string.Empty,
                    message.To.Mailboxes.Select(m => m.Address).ToList(),
                    message.TextBody ?? string.Empty,
                    message.HtmlBody ?? string.Empty,
                    message.Date.UtcDateTime,
                    attachments));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to read IMAP message UID {Uid}", uid);
            }
        }

        await client.DisconnectAsync(true, cancellationToken);
        return messages;
    }

    public async Task MarkAsProcessedAsync(string messageId, MailboxConfigurationDto config, CancellationToken cancellationToken)
    {
        ValidateImapConfig(config);
        if (!UniqueId.TryParse(messageId, out var uid))
            return;

        using var client = new ImapClient();
        await ConnectAsync(client, config, cancellationToken);
        var inbox = client.Inbox;
        await inbox.OpenAsync(FolderAccess.ReadWrite, cancellationToken);
        await inbox.AddFlagsAsync(uid, MessageFlags.Seen, true, cancellationToken);

        if (!string.IsNullOrWhiteSpace(config.ProcessedFolderName))
        {
            try
            {
                var folder = await GetOrCreateFolderAsync(client, config.ProcessedFolderName!, cancellationToken);
                await inbox.MoveToAsync(uid, folder, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not move message {MessageId} to processed folder", messageId);
            }
        }

        await client.DisconnectAsync(true, cancellationToken);
    }

    public async Task<ConnectionTestResult> TestConnectionAsync(MailboxConfigurationDto config, CancellationToken cancellationToken)
    {
        try
        {
            ValidateImapConfig(config);
            using var client = new ImapClient();
            await ConnectAsync(client, config, cancellationToken);
            await client.Inbox.OpenAsync(FolderAccess.ReadOnly, cancellationToken);
            var unread = await client.Inbox.SearchAsync(SearchQuery.NotSeen, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
            return new ConnectionTestResult(true, "IMAP connection successful", unread.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "IMAP connection test failed for {Email}", config.EmailAddress);
            return new ConnectionTestResult(false, ex.Message);
        }
    }

    private static void ValidateImapConfig(MailboxConfigurationDto config)
    {
        if (string.IsNullOrWhiteSpace(config.ImapHost))
            throw new InvalidOperationException("IMAP host is required.");
        if (string.IsNullOrWhiteSpace(config.ImapUsername))
            throw new InvalidOperationException("IMAP username is required.");
        if (string.IsNullOrWhiteSpace(config.ImapPassword))
            throw new InvalidOperationException("IMAP password is required.");
    }

    private static async Task ConnectAsync(ImapClient client, MailboxConfigurationDto config, CancellationToken cancellationToken)
    {
        var port = config.ImapPort ?? (config.UseSsl ? 993 : 143);
        await client.ConnectAsync(config.ImapHost!, port, config.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable, cancellationToken);
        await client.AuthenticateAsync(config.ImapUsername!, config.ImapPassword!, cancellationToken);
    }

    private static List<EmailAttachmentDto> ExtractAttachments(MimeMessage message)
    {
        var attachments = new List<EmailAttachmentDto>();
        foreach (var part in message.Attachments.OfType<MimePart>())
        {
            using var ms = new MemoryStream();
            part.Content.DecodeTo(ms);
            var content = ms.ToArray();
            if (content.Length == 0) continue;

            var fileName = part.FileName ?? part.ContentDisposition?.FileName ?? "attachment.bin";
            attachments.Add(new EmailAttachmentDto(
                Guid.NewGuid().ToString("N"),
                fileName,
                part.ContentType.MimeType,
                content.Length,
                content,
                FileHashHelper.ComputeSha256(content)));
        }

        return attachments;
    }

    private static async Task<IMailFolder> GetOrCreateFolderAsync(ImapClient client, string folderPath, CancellationToken cancellationToken)
    {
        var parts = folderPath.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        IMailFolder current = client.Inbox;
        foreach (var part in parts)
        {
            var subfolders = await current.GetSubfoldersAsync(false, cancellationToken);
            var existing = subfolders.FirstOrDefault(f => f.Name.Equals(part, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                current = existing;
                continue;
            }

            current = await current.CreateAsync(part, true, cancellationToken);
        }

        return current;
    }
}

public class MicrosoftGraphEmailConnector : IEmailConnector
{
    public Task<IEnumerable<EmailMessageDto>> FetchNewEmailsAsync(MailboxConfigurationDto config, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Microsoft Graph connector will be implemented in a future release. Configure OAuth credentials first.");

    public Task MarkAsProcessedAsync(string messageId, MailboxConfigurationDto config, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Microsoft Graph connector will be implemented in a future release.");

    public Task<ConnectionTestResult> TestConnectionAsync(MailboxConfigurationDto config, CancellationToken cancellationToken) =>
        Task.FromResult(new ConnectionTestResult(false, "Microsoft Graph connector not yet implemented in MVP."));
}

public class GmailEmailConnector : IEmailConnector
{
    public Task<IEnumerable<EmailMessageDto>> FetchNewEmailsAsync(MailboxConfigurationDto config, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Gmail connector will be implemented in a future release.");

    public Task MarkAsProcessedAsync(string messageId, MailboxConfigurationDto config, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Gmail connector will be implemented in a future release.");

    public Task<ConnectionTestResult> TestConnectionAsync(MailboxConfigurationDto config, CancellationToken cancellationToken) =>
        Task.FromResult(new ConnectionTestResult(false, "Gmail connector not yet implemented in MVP."));
}

public class EmailConnectorFactory : IEmailConnectorFactory
{
    private readonly IServiceProvider _serviceProvider;

    public EmailConnectorFactory(IServiceProvider serviceProvider) => _serviceProvider = serviceProvider;

    public IEmailConnector GetConnector(EmailProvider provider) => provider switch
    {
        EmailProvider.Imap => _serviceProvider.GetRequiredService<ImapEmailConnector>(),
        EmailProvider.MicrosoftGraph => _serviceProvider.GetRequiredService<MicrosoftGraphEmailConnector>(),
        EmailProvider.Gmail => _serviceProvider.GetRequiredService<GmailEmailConnector>(),
        _ => throw new ArgumentOutOfRangeException(nameof(provider))
    };
}
