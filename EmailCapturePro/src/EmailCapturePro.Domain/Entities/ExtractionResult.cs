using EmailCapturePro.Domain.Common;

namespace EmailCapturePro.Domain.Entities;

public class ExtractionResult : BaseEntity
{
    public Guid EmailAttachmentId { get; set; }
    public string? InvoiceNumber { get; set; }
    public string? PurchaseOrderNumber { get; set; }
    public DateTime? DocumentDate { get; set; }
    public decimal? TotalAmount { get; set; }
    public string? Currency { get; set; }
    public string? ExtractedJson { get; set; }
    public bool UsedOcr { get; set; }
    public bool UsedAi { get; set; }

    public EmailAttachment EmailAttachment { get; set; } = null!;
}
