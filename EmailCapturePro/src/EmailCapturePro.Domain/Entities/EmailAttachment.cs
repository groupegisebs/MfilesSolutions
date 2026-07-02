using EmailCapturePro.Domain.Common;
using EmailCapturePro.Domain.Enums;

namespace EmailCapturePro.Domain.Entities;

public class EmailAttachment : BaseEntity
{
    public Guid EmailMessageId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string FileHash { get; set; } = string.Empty;
    public string? TempFilePath { get; set; }
    public bool IsIgnored { get; set; }
    public string? IgnoreReason { get; set; }

    public EmailMessage EmailMessage { get; set; } = null!;
    public ClassificationResult? ClassificationResult { get; set; }
    public ExtractionResult? ExtractionResult { get; set; }
    public ICollection<ProcessingJob> ProcessingJobs { get; set; } = [];
}
