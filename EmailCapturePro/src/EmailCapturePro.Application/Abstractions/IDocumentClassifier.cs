using EmailCapturePro.Application.DTOs;

namespace EmailCapturePro.Application.Abstractions;

public interface IDocumentClassifier
{
    Task<ClassificationResultDto> ClassifyAsync(EmailMessageDto email, EmailAttachmentDto attachment, Guid tenantId, CancellationToken cancellationToken = default);
}
