using EmailCapturePro.Domain.Common;
using EmailCapturePro.Domain.Enums;

namespace EmailCapturePro.Domain.Entities;

public class BusinessParty : BaseEntity
{
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public BusinessPartyType Type { get; set; }
    public string EmailDomains { get; set; } = string.Empty;
    public string KnownEmails { get; set; } = string.Empty;
    public string Keywords { get; set; } = string.Empty;
    public int? MFilesObjectId { get; set; }
    public bool IsActive { get; set; } = true;

    public Tenant Tenant { get; set; } = null!;
}
