using EmailCapturePro.Domain.Common;

namespace EmailCapturePro.Domain.Entities;

public class AuditLog : BaseEntity
{
    public Guid TenantId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string? DetailsJson { get; set; }
    public string IpAddress { get; set; } = string.Empty;

    public Tenant Tenant { get; set; } = null!;
}
