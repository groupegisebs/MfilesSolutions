using EmailCapturePro.Domain.Common;
using EmailCapturePro.Domain.Enums;

namespace EmailCapturePro.Domain.Entities;

public class MailboxConfiguration : BaseEntity
{
    public Guid TenantId { get; set; }
    public EmailProvider Provider { get; set; }
    public string EmailAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public int PollingIntervalMinutes { get; set; } = 5;
    public DateTime? LastSyncDate { get; set; }

    public string? OAuthTenantId { get; set; }
    public string? OAuthClientId { get; set; }
    public string? OAuthClientSecretEncrypted { get; set; }
    public string? RefreshTokenEncrypted { get; set; }

    public string? ImapHost { get; set; }
    public int? ImapPort { get; set; }
    public string? ImapUsername { get; set; }
    public string? ImapPasswordEncrypted { get; set; }
    public bool UseSsl { get; set; } = true;

    public string DefaultMFilesVault { get; set; } = string.Empty;
    public string? ProcessedFolderName { get; set; } = "EmailCapturePro/Processed";

    public Tenant Tenant { get; set; } = null!;
    public ICollection<EmailMessage> EmailMessages { get; set; } = [];
    public ICollection<ProcessingJob> ProcessingJobs { get; set; } = [];
}
