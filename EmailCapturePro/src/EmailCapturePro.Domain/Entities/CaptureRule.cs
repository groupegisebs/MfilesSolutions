using EmailCapturePro.Domain.Common;
using EmailCapturePro.Domain.Enums;

namespace EmailCapturePro.Domain.Entities;

public class CaptureRule : BaseEntity
{
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Priority { get; set; }
    public bool IsActive { get; set; } = true;
    public DocumentType TargetDocumentType { get; set; }
    public string? SubjectContains { get; set; }
    public string? BodyContains { get; set; }
    public string? SenderContains { get; set; }
    public string? FileNamePattern { get; set; }
    public string? SenderDomain { get; set; }
    public string? KeywordsJson { get; set; }

    public Tenant Tenant { get; set; } = null!;
}
