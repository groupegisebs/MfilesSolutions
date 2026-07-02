namespace EmailCapturePro.Domain.Enums;

public enum ProcessingStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3,
    Duplicate = 4,
    Ignored = 5
}
