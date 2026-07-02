using EmailCapturePro.Domain.Common;
using EmailCapturePro.Domain.Enums;

namespace EmailCapturePro.Domain.Entities;

public class MFilesMapping : BaseEntity
{
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string VaultId { get; set; } = string.Empty;
    public int ObjectTypeId { get; set; }
    public int ClassId { get; set; }
    public int? WorkflowId { get; set; }
    public int? WorkflowStateId { get; set; }
    public DocumentType? DocumentType { get; set; }
    public BusinessPartyType? BusinessPartyType { get; set; }
    public string PropertiesJson { get; set; } = "{}";
    public bool IsDefault { get; set; }

    public Tenant Tenant { get; set; } = null!;
}
