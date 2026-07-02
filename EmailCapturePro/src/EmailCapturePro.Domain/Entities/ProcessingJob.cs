using EmailCapturePro.Domain.Common;
using EmailCapturePro.Domain.Enums;

namespace EmailCapturePro.Domain.Entities;

public class ProcessingJob : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid MailboxConfigurationId { get; set; }
    public Guid? EmailMessageId { get; set; }
    public Guid? EmailAttachmentId { get; set; }
    public ProcessingStatus Status { get; set; } = ProcessingStatus.Pending;
    public string CorrelationId { get; set; } = Guid.NewGuid().ToString("N");
    public int RetryCount { get; set; }
    public int MaxRetries { get; set; } = 3;
    public string? ErrorMessage { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public long? DurationMs { get; set; }
    public int? MFilesObjectId { get; set; }
    public string? MFilesVaultId { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public MailboxConfiguration MailboxConfiguration { get; set; } = null!;
    public EmailMessage? EmailMessage { get; set; }
    public EmailAttachment? EmailAttachment { get; set; }
    public ICollection<ProcessingLog> Logs { get; set; } = [];
}
