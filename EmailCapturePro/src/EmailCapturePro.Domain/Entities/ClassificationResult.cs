using EmailCapturePro.Domain.Common;
using EmailCapturePro.Domain.Enums;

namespace EmailCapturePro.Domain.Entities;

public class ClassificationResult : BaseEntity
{
    public Guid EmailAttachmentId { get; set; }
    public DocumentType DocumentType { get; set; }
    public double Confidence { get; set; }
    public string? MatchedRuleName { get; set; }
    public string? Reason { get; set; }
    public bool UsedAi { get; set; }

    public EmailAttachment EmailAttachment { get; set; } = null!;
}
