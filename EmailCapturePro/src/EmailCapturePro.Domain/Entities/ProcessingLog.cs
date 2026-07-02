using EmailCapturePro.Domain.Common;

namespace EmailCapturePro.Domain.Entities;

public class ProcessingLog : BaseEntity
{
    public Guid ProcessingJobId { get; set; }
    public string Level { get; set; } = "Information";
    public string Step { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ExceptionDetails { get; set; }
    public string? MetadataJson { get; set; }

    public ProcessingJob ProcessingJob { get; set; } = null!;
}
