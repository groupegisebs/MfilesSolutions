using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using EmailCapturePro.Application.Abstractions;
using EmailCapturePro.Application.DTOs;
using EmailCapturePro.Application.Options;
using EmailCapturePro.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EmailCapturePro.Application.Services;

public class RuleBasedDocumentClassifier : IDocumentClassifier
{
    private readonly ICaptureRuleRepository _ruleRepository;
    private readonly ILogger<RuleBasedDocumentClassifier> _logger;

    public RuleBasedDocumentClassifier(ICaptureRuleRepository ruleRepository, ILogger<RuleBasedDocumentClassifier> logger)
    {
        _ruleRepository = ruleRepository;
        _logger = logger;
    }

    public async Task<ClassificationResultDto> ClassifyAsync(
        EmailMessageDto email,
        EmailAttachmentDto attachment,
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var rules = await _ruleRepository.GetActiveRulesAsync(tenantId, cancellationToken);
        var fileName = attachment.FileName.ToLowerInvariant();
        var subject = email.Subject.ToLowerInvariant();
        var body = email.BodyText.ToLowerInvariant();
        var sender = email.FromAddress.ToLowerInvariant();
        var senderDomain = sender.Contains('@') ? sender.Split('@')[1] : sender;

        foreach (var rule in rules.OrderBy(r => r.Priority))
        {
            if (Matches(rule, fileName, subject, body, sender, senderDomain))
            {
                _logger.LogDebug("Attachment {FileName} matched rule {RuleName}", attachment.FileName, rule.Name);
                return new ClassificationResultDto(rule.TargetDocumentType, 0.85, rule.Name, $"Matched rule: {rule.Name}");
            }
        }

        var heuristic = ClassifyByHeuristics(fileName, subject, body);
        return heuristic;
    }

    private static ClassificationResultDto ClassifyByHeuristics(string fileName, string subject, string body)
    {
        if (ContainsAny(fileName, subject, body, "facture", "invoice", "factura"))
            return new ClassificationResultDto(DocumentType.SupplierInvoice, 0.7, null, "Heuristic: invoice keywords");

        if (ContainsAny(fileName, subject, body, "bon de commande", "purchase order", "po-"))
            return new ClassificationResultDto(DocumentType.PurchaseOrder, 0.7, null, "Heuristic: PO keywords");

        if (ContainsAny(fileName, subject, body, "contrat", "contract"))
            return new ClassificationResultDto(DocumentType.Contract, 0.65, null, "Heuristic: contract keywords");

        if (ContainsAny(fileName, subject, body, "recu", "receipt"))
            return new ClassificationResultDto(DocumentType.Receipt, 0.65, null, "Heuristic: receipt keywords");

        if (ContainsAny(fileName, subject, body, "cv", "resume", "curriculum"))
            return new ClassificationResultDto(DocumentType.Cv, 0.65, null, "Heuristic: CV keywords");

        if (ContainsAny(fileName, subject, body, "rapport", "report"))
            return new ClassificationResultDto(DocumentType.Report, 0.6, null, "Heuristic: report keywords");

        return new ClassificationResultDto(DocumentType.Unknown, 0.3, null, "No matching rule or heuristic");
    }

    private static bool Matches(
        Domain.Entities.CaptureRule rule,
        string fileName,
        string subject,
        string body,
        string sender,
        string senderDomain)
    {
        if (!string.IsNullOrWhiteSpace(rule.SubjectContains) &&
            !subject.Contains(rule.SubjectContains.ToLowerInvariant()))
            return false;

        if (!string.IsNullOrWhiteSpace(rule.BodyContains) &&
            !body.Contains(rule.BodyContains.ToLowerInvariant()))
            return false;

        if (!string.IsNullOrWhiteSpace(rule.SenderContains) &&
            !sender.Contains(rule.SenderContains.ToLowerInvariant()))
            return false;

        if (!string.IsNullOrWhiteSpace(rule.SenderDomain) &&
            !senderDomain.Equals(rule.SenderDomain.ToLowerInvariant(), StringComparison.OrdinalIgnoreCase))
            return false;

        if (!string.IsNullOrWhiteSpace(rule.FileNamePattern))
        {
            try
            {
                if (!Regex.IsMatch(fileName, rule.FileNamePattern, RegexOptions.IgnoreCase))
                    return false;
            }
            catch
            {
                if (!fileName.Contains(rule.FileNamePattern.ToLowerInvariant()))
                    return false;
            }
        }

        if (!string.IsNullOrWhiteSpace(rule.KeywordsJson))
        {
            var keywords = rule.KeywordsJson.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (keywords.Length > 0 && !keywords.Any(k => ContainsAny(fileName, subject, body, k.ToLowerInvariant())))
                return false;
        }

        return true;
    }

    private static bool ContainsAny(string fileName, string subject, string body, params string[] terms) =>
        terms.Any(t => fileName.Contains(t) || subject.Contains(t) || body.Contains(t));
}

public interface ICaptureRuleRepository
{
    Task<IReadOnlyList<Domain.Entities.CaptureRule>> GetActiveRulesAsync(Guid tenantId, CancellationToken cancellationToken);
}

public interface IBusinessPartyRepository
{
    Task<IReadOnlyList<Domain.Entities.BusinessParty>> GetActivePartiesAsync(Guid tenantId, CancellationToken cancellationToken);
}

public interface IMailboxRepository
{
    Task<Domain.Entities.MailboxConfiguration?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Domain.Entities.MailboxConfiguration>> GetActiveMailboxesAsync(CancellationToken cancellationToken);
    Task<MailboxConfigurationDto?> GetDtoByIdAsync(Guid id, CancellationToken cancellationToken);
}

public interface IProcessingJobRepository
{
    Task<Domain.Entities.ProcessingJob?> GetByIdempotencyKeyAsync(string key, CancellationToken cancellationToken);
    Task AddAsync(Domain.Entities.ProcessingJob job, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
    Task AddLogAsync(Domain.Entities.ProcessingLog log, CancellationToken cancellationToken);
    Task UpdateJobAsync(Domain.Entities.ProcessingJob job, CancellationToken cancellationToken);
    Task<IReadOnlyList<Domain.Entities.ProcessingJob>> GetRecentJobsAsync(int take, CancellationToken cancellationToken);
    Task<Domain.Entities.ProcessingJob?> GetByIdWithLogsAsync(Guid id, CancellationToken cancellationToken);
}

public interface IEmailMessageRepository
{
    Task<bool> ExistsByExternalIdAsync(Guid mailboxId, string externalMessageId, CancellationToken cancellationToken);
    Task AddAsync(Domain.Entities.EmailMessage message, CancellationToken cancellationToken);
}

public interface IMFilesMappingRepository
{
    Task<Domain.Entities.MFilesMapping?> FindMappingAsync(Guid tenantId, DocumentType documentType, BusinessPartyType? partyType, CancellationToken cancellationToken);
    Task<IReadOnlyList<Domain.Entities.MFilesMapping>> GetAllAsync(Guid tenantId, CancellationToken cancellationToken);
}

public interface ITenantContext
{
    Guid TenantId { get; }
}

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken);
}

public static class FileHashHelper
{
    public static string ComputeSha256(byte[] content)
    {
        var hash = SHA256.HashData(content);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
