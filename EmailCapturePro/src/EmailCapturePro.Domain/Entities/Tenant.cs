using EmailCapturePro.Domain.Common;

namespace EmailCapturePro.Domain.Entities;

public class Tenant : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<MailboxConfiguration> Mailboxes { get; set; } = [];
    public ICollection<CaptureRule> CaptureRules { get; set; } = [];
    public ICollection<MFilesMapping> MFilesMappings { get; set; } = [];
    public ICollection<BusinessParty> BusinessParties { get; set; } = [];
    public ICollection<ProcessingJob> ProcessingJobs { get; set; } = [];
}
