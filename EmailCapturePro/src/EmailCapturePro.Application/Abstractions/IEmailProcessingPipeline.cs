using EmailCapturePro.Application.DTOs;

namespace EmailCapturePro.Application.Abstractions;

public interface IEmailProcessingPipeline
{
    Task ProcessMailboxAsync(Guid mailboxId, CancellationToken cancellationToken = default);
    Task<ProcessingJobDto> ProcessEmailAsync(Guid mailboxId, EmailMessageDto email, CancellationToken cancellationToken = default);
}
