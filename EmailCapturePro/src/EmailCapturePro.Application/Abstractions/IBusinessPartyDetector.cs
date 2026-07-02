using EmailCapturePro.Application.DTOs;

namespace EmailCapturePro.Application.Abstractions;

public interface IBusinessPartyDetector
{
    Task<BusinessPartyDetectionResultDto> DetectAsync(EmailMessageDto email, EmailAttachmentDto attachment, Guid tenantId, CancellationToken cancellationToken = default);
}
