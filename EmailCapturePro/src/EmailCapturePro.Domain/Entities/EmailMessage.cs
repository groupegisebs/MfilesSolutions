using EmailCapturePro.Domain.Common;

namespace EmailCapturePro.Domain.Entities;

public class EmailMessage : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid MailboxConfigurationId { get; set; }
    public string ExternalMessageId { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
    public string ToAddresses { get; set; } = string.Empty;
    public string BodyText { get; set; } = string.Empty;
    public string BodyHtml { get; set; } = string.Empty;
    public DateTime ReceivedAt { get; set; }
    public bool IsProcessed { get; set; }
    public DateTime? ProcessedAt { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public MailboxConfiguration MailboxConfiguration { get; set; } = null!;
    public ICollection<EmailAttachment> Attachments { get; set; } = [];
    public ICollection<ProcessingJob> ProcessingJobs { get; set; } = [];
}
