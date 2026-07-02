using EmailCapturePro.Application.Abstractions;
using EmailCapturePro.Application.DTOs;
using EmailCapturePro.Domain.Enums;

namespace EmailCapturePro.Application.Services;

public class DomainBusinessPartyDetector : IBusinessPartyDetector
{
    private readonly IBusinessPartyRepository _repository;

    public DomainBusinessPartyDetector(IBusinessPartyRepository repository)
    {
        _repository = repository;
    }

    public async Task<BusinessPartyDetectionResultDto> DetectAsync(
        EmailMessageDto email,
        EmailAttachmentDto attachment,
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var parties = await _repository.GetActivePartiesAsync(tenantId, cancellationToken);
        var from = email.FromAddress.ToLowerInvariant();
        var domain = from.Contains('@') ? from.Split('@')[1] : from;
        var searchText = $"{email.Subject} {email.BodyText} {attachment.FileName}".ToLowerInvariant();

        foreach (var party in parties)
        {
            var knownEmails = party.KnownEmails.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(e => e.ToLowerInvariant());
            if (knownEmails.Contains(from))
            {
                return new BusinessPartyDetectionResultDto(party.Name, party.Type, party.MFilesObjectId, 0.95,
                    $"Matched known email: {from}");
            }

            var domains = party.EmailDomains.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(d => d.ToLowerInvariant());
            if (domains.Any(d => domain.Equals(d, StringComparison.OrdinalIgnoreCase) || domain.EndsWith("." + d)))
            {
                return new BusinessPartyDetectionResultDto(party.Name, party.Type, party.MFilesObjectId, 0.85,
                    $"Matched domain: {domain}");
            }

            var keywords = party.Keywords.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(k => k.ToLowerInvariant());
            if (keywords.Any(k => searchText.Contains(k)))
            {
                return new BusinessPartyDetectionResultDto(party.Name, party.Type, party.MFilesObjectId, 0.7,
                    "Matched keyword in email or attachment");
            }
        }

        return new BusinessPartyDetectionResultDto(null, null, null, 0, "No business party matched");
    }
}
