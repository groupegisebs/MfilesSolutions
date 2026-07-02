using System.Diagnostics;
using System.Text.Json;
using EmailCapturePro.Application.Abstractions;
using EmailCapturePro.Application.DTOs;
using EmailCapturePro.Application.Options;
using EmailCapturePro.Domain.Entities;
using EmailCapturePro.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EmailCapturePro.Application.Services;

public class EmailProcessingPipeline : IEmailProcessingPipeline
{
    private readonly IMailboxRepository _mailboxRepository;
    private readonly IEmailConnectorFactory _connectorFactory;
    private readonly IEmailMessageRepository _emailMessageRepository;
    private readonly IProcessingJobRepository _processingJobRepository;
    private readonly IDocumentClassifier _classifier;
    private readonly IBusinessPartyDetector _partyDetector;
    private readonly IMFilesService _mFilesService;
    private readonly IMFilesMappingRepository _mappingRepository;
    private readonly IAttachmentStorageService _storageService;
    private readonly EmailCaptureOptions _options;
    private readonly ILogger<EmailProcessingPipeline> _logger;

    public EmailProcessingPipeline(
        IMailboxRepository mailboxRepository,
        IEmailConnectorFactory connectorFactory,
        IEmailMessageRepository emailMessageRepository,
        IProcessingJobRepository processingJobRepository,
        IDocumentClassifier classifier,
        IBusinessPartyDetector partyDetector,
        IMFilesService mFilesService,
        IMFilesMappingRepository mappingRepository,
        IAttachmentStorageService storageService,
        IOptions<EmailCaptureOptions> options,
        ILogger<EmailProcessingPipeline> logger)
    {
        _mailboxRepository = mailboxRepository;
        _connectorFactory = connectorFactory;
        _emailMessageRepository = emailMessageRepository;
        _processingJobRepository = processingJobRepository;
        _classifier = classifier;
        _partyDetector = partyDetector;
        _mFilesService = mFilesService;
        _mappingRepository = mappingRepository;
        _storageService = storageService;
        _options = options.Value;
        _logger = logger;
    }

    public async Task ProcessMailboxAsync(Guid mailboxId, CancellationToken cancellationToken = default)
    {
        var config = await _mailboxRepository.GetDtoByIdAsync(mailboxId, cancellationToken);
        if (config is null || !config.IsActive)
        {
            _logger.LogWarning("Mailbox {MailboxId} not found or inactive", mailboxId);
            return;
        }

        var connector = _connectorFactory.GetConnector(config.Provider);
        var emails = await connector.FetchNewEmailsAsync(config, cancellationToken);

        foreach (var email in emails)
        {
            try
            {
                await ProcessEmailAsync(mailboxId, email, cancellationToken);
                await connector.MarkAsProcessedAsync(email.MessageId, config, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process email {MessageId} from mailbox {MailboxId}", email.MessageId, mailboxId);
            }
        }

        var mailbox = await _mailboxRepository.GetByIdAsync(mailboxId, cancellationToken);
        if (mailbox is not null)
        {
            mailbox.LastSyncDate = DateTime.UtcNow;
            mailbox.UpdatedAt = DateTime.UtcNow;
            await _processingJobRepository.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<ProcessingJobDto> ProcessEmailAsync(Guid mailboxId, EmailMessageDto email, CancellationToken cancellationToken = default)
    {
        var mailbox = await _mailboxRepository.GetByIdAsync(mailboxId, cancellationToken)
            ?? throw new InvalidOperationException($"Mailbox {mailboxId} not found");

        if (await _emailMessageRepository.ExistsByExternalIdAsync(mailboxId, email.MessageId, cancellationToken))
        {
            _logger.LogDebug("Email {MessageId} already processed", email.MessageId);
            return new ProcessingJobDto(Guid.Empty, ProcessingStatus.Duplicate, string.Empty, "Email already processed", null, null);
        }

        var emailEntity = new EmailMessage
        {
            TenantId = mailbox.TenantId,
            MailboxConfigurationId = mailboxId,
            ExternalMessageId = email.MessageId,
            Subject = email.Subject,
            FromAddress = email.FromAddress,
            FromName = email.FromName,
            ToAddresses = string.Join(";", email.ToAddresses),
            BodyText = email.BodyText,
            BodyHtml = email.BodyHtml,
            ReceivedAt = email.ReceivedAt,
            IsProcessed = false
        };
        await _emailMessageRepository.AddAsync(emailEntity, cancellationToken);
        await _processingJobRepository.SaveChangesAsync(cancellationToken);

        ProcessingJob? lastJob = null;

        foreach (var attachment in email.Attachments)
        {
            var idempotencyKey = $"{email.MessageId}:{attachment.FileHash}";
            var existing = await _processingJobRepository.GetByIdempotencyKeyAsync(idempotencyKey, cancellationToken);
            if (existing is not null)
            {
                _logger.LogInformation("Skipping duplicate attachment {FileHash}", attachment.FileHash);
                continue;
            }

            var job = new ProcessingJob
            {
                TenantId = mailbox.TenantId,
                MailboxConfigurationId = mailboxId,
                EmailMessageId = emailEntity.Id,
                Status = ProcessingStatus.Processing,
                IdempotencyKey = idempotencyKey,
                StartedAt = DateTime.UtcNow
            };

            var stopwatch = Stopwatch.StartNew();
            await _processingJobRepository.AddAsync(job, cancellationToken);
            await LogStepAsync(job, "Start", "Processing attachment started", cancellationToken);

            try
            {
                if (!IsAttachmentAllowed(attachment, out var ignoreReason))
                {
                    job.Status = ProcessingStatus.Ignored;
                    job.ErrorMessage = ignoreReason;
                    await LogStepAsync(job, "Filter", ignoreReason!, cancellationToken);
                    await FinalizeJobAsync(job, stopwatch, cancellationToken);
                    lastJob = job;
                    continue;
                }

                var vaultId = mailbox.DefaultMFilesVault;
                if (await _mFilesService.ObjectExistsByHashAsync(vaultId, attachment.FileHash, cancellationToken))
                {
                    job.Status = ProcessingStatus.Duplicate;
                    job.ErrorMessage = "Duplicate file hash detected in M-Files";
                    await LogStepAsync(job, "DuplicateCheck", job.ErrorMessage, cancellationToken);
                    await FinalizeJobAsync(job, stopwatch, cancellationToken);
                    lastJob = job;
                    continue;
                }

                await using var stream = new MemoryStream(attachment.Content);
                var tempPath = await _storageService.SaveAsync(stream, attachment.FileName, cancellationToken);
                await LogStepAsync(job, "Storage", $"Saved to {tempPath}", cancellationToken);

                var attachmentEntity = new EmailAttachment
                {
                    EmailMessageId = emailEntity.Id,
                    FileName = attachment.FileName,
                    ContentType = attachment.ContentType,
                    SizeBytes = attachment.SizeBytes,
                    FileHash = attachment.FileHash,
                    TempFilePath = tempPath
                };
                emailEntity.Attachments.Add(attachmentEntity);
                await _processingJobRepository.SaveChangesAsync(cancellationToken);
                job.EmailAttachmentId = attachmentEntity.Id;

                var classification = await _classifier.ClassifyAsync(email, attachment, mailbox.TenantId, cancellationToken);
                attachmentEntity.ClassificationResult = new ClassificationResult
                {
                    EmailAttachmentId = attachmentEntity.Id,
                    DocumentType = classification.DocumentType,
                    Confidence = classification.Confidence,
                    MatchedRuleName = classification.MatchedRuleName,
                    Reason = classification.Reason
                };
                await LogStepAsync(job, "Classification", $"{classification.DocumentType} ({classification.Confidence:P0})", cancellationToken,
                    JsonSerializer.Serialize(classification));

                var party = await _partyDetector.DetectAsync(email, attachment, mailbox.TenantId, cancellationToken);
                await LogStepAsync(job, "PartyDetection", party.Reason, cancellationToken, JsonSerializer.Serialize(party));

                var mapping = await _mappingRepository.FindMappingAsync(
                    mailbox.TenantId, classification.DocumentType, party.PartyType, cancellationToken)
                    ?? throw new InvalidOperationException($"No M-Files mapping found for {classification.DocumentType}");

                var properties = BuildProperties(email, attachment, classification, party, mapping);
                var createRequest = new MFilesDocumentCreateRequest(
                    mapping.VaultId,
                    mapping.ObjectTypeId,
                    mapping.ClassId,
                    $"{classification.DocumentType}: {attachment.FileName}",
                    tempPath,
                    attachment.FileHash,
                    mapping.WorkflowId,
                    mapping.WorkflowStateId,
                    properties);

                var creation = await _mFilesService.CreateDocumentAsync(createRequest, cancellationToken);
                if (!creation.Success)
                    throw new InvalidOperationException(creation.ErrorMessage ?? "M-Files document creation failed");

                job.MFilesObjectId = creation.ObjectId;
                job.MFilesVaultId = mapping.VaultId;
                await LogStepAsync(job, "MFilesCreate", $"ObjectId={creation.ObjectId}", cancellationToken);

                if (mapping.WorkflowId.HasValue && mapping.WorkflowStateId.HasValue && creation.ObjectId.HasValue)
                {
                    await _mFilesService.StartWorkflowAsync(
                        mapping.VaultId, creation.ObjectId.Value, mapping.WorkflowId.Value, mapping.WorkflowStateId.Value, cancellationToken);
                    await LogStepAsync(job, "Workflow", "Workflow started", cancellationToken);
                }

                job.Status = ProcessingStatus.Completed;
                await FinalizeJobAsync(job, stopwatch, cancellationToken);
                lastJob = job;
            }
            catch (Exception ex)
            {
                job.Status = ProcessingStatus.Failed;
                job.ErrorMessage = ex.Message;
                job.RetryCount++;
                await LogStepAsync(job, "Error", ex.Message, cancellationToken, exceptionDetails: ex.ToString());
                await FinalizeJobAsync(job, stopwatch, cancellationToken);
                _logger.LogError(ex, "Processing failed for job {JobId}", job.Id);
                lastJob = job;
            }
        }

        emailEntity.IsProcessed = true;
        emailEntity.ProcessedAt = DateTime.UtcNow;
        emailEntity.UpdatedAt = DateTime.UtcNow;
        await _processingJobRepository.SaveChangesAsync(cancellationToken);

        return lastJob is null
            ? new ProcessingJobDto(Guid.Empty, ProcessingStatus.Ignored, string.Empty, "No processable attachments", null, null)
            : new ProcessingJobDto(lastJob.Id, lastJob.Status, lastJob.CorrelationId, lastJob.ErrorMessage, lastJob.MFilesObjectId, lastJob.DurationMs);
    }

    private bool IsAttachmentAllowed(EmailAttachmentDto attachment, out string? reason)
    {
        var extension = Path.GetExtension(attachment.FileName).ToLowerInvariant();
        if (!_options.AllowedExtensions.Contains(extension))
        {
            reason = $"Extension {extension} not allowed";
            return false;
        }

        if (attachment.SizeBytes > _options.MaxAttachmentSizeBytes)
        {
            reason = "Attachment exceeds max size";
            return false;
        }

        if (attachment.SizeBytes < _options.MinAttachmentSizeBytes)
        {
            reason = "Attachment too small (likely logo/signature)";
            return false;
        }

        var lowerName = attachment.FileName.ToLowerInvariant();
        if (_options.IgnoredFileNamePatterns.Any(p => lowerName.Contains(p)))
        {
            reason = "Attachment matches ignored filename pattern";
            return false;
        }

        reason = null;
        return true;
    }

    private static Dictionary<string, object> BuildProperties(
        EmailMessageDto email,
        EmailAttachmentDto attachment,
        ClassificationResultDto classification,
        BusinessPartyDetectionResultDto party,
        MFilesMapping mapping)
    {
        var properties = new Dictionary<string, object>
        {
            ["EmailSubject"] = email.Subject,
            ["EmailFrom"] = email.FromAddress,
            ["ReceivedAt"] = email.ReceivedAt,
            ["DocumentType"] = classification.DocumentType.ToString(),
            ["FileHash"] = attachment.FileHash,
            ["OriginalFileName"] = attachment.FileName
        };

        if (!string.IsNullOrWhiteSpace(party.PartyName))
            properties["BusinessParty"] = party.PartyName;

        if (party.MFilesObjectId.HasValue)
            properties["BusinessPartyObjectId"] = party.MFilesObjectId.Value;

        if (!string.IsNullOrWhiteSpace(mapping.PropertiesJson) && mapping.PropertiesJson != "{}")
        {
            try
            {
                var extra = JsonSerializer.Deserialize<Dictionary<string, object>>(mapping.PropertiesJson);
                if (extra is not null)
                {
                    foreach (var kv in extra)
                        properties[kv.Key] = kv.Value;
                }
            }
            catch
            {
                // Ignore malformed mapping JSON in MVP.
            }
        }

        return properties;
    }

    private async Task LogStepAsync(
        ProcessingJob job,
        string step,
        string message,
        CancellationToken cancellationToken,
        string? metadataJson = null,
        string? exceptionDetails = null)
    {
        await _processingJobRepository.AddLogAsync(new ProcessingLog
        {
            ProcessingJobId = job.Id,
            Step = step,
            Message = message,
            Level = exceptionDetails is null ? "Information" : "Error",
            MetadataJson = metadataJson,
            ExceptionDetails = exceptionDetails
        }, cancellationToken);
    }

    private async Task FinalizeJobAsync(ProcessingJob job, Stopwatch stopwatch, CancellationToken cancellationToken)
    {
        stopwatch.Stop();
        job.CompletedAt = DateTime.UtcNow;
        job.DurationMs = stopwatch.ElapsedMilliseconds;
        job.UpdatedAt = DateTime.UtcNow;
        await _processingJobRepository.UpdateJobAsync(job, cancellationToken);
    }
}
