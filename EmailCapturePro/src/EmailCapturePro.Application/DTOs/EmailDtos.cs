using EmailCapturePro.Domain.Enums;

namespace EmailCapturePro.Application.DTOs;

public record EmailMessageDto(
    string MessageId,
    string Subject,
    string FromAddress,
    string FromName,
    IReadOnlyList<string> ToAddresses,
    string BodyText,
    string BodyHtml,
    DateTime ReceivedAt,
    IReadOnlyList<EmailAttachmentDto> Attachments);

public record EmailAttachmentDto(
    string AttachmentId,
    string FileName,
    string ContentType,
    long SizeBytes,
    byte[] Content,
    string FileHash);

public record MailboxConfigurationDto(
    Guid Id,
    Guid TenantId,
    EmailProvider Provider,
    string EmailAddress,
    bool IsActive,
    int PollingIntervalMinutes,
    DateTime? LastSyncDate,
    string? OAuthTenantId,
    string? OAuthClientId,
    string? OAuthClientSecret,
    string? RefreshToken,
    string? ImapHost,
    int? ImapPort,
    string? ImapUsername,
    string? ImapPassword,
    bool UseSsl,
    string DefaultMFilesVault,
    string? ProcessedFolderName);

public record ClassificationResultDto(
    DocumentType DocumentType,
    double Confidence,
    string? MatchedRuleName,
    string Reason);

public record BusinessPartyDetectionResultDto(
    string? PartyName,
    BusinessPartyType? PartyType,
    int? MFilesObjectId,
    double Confidence,
    string Reason);

public record MFilesDocumentCreateRequest(
    string VaultId,
    int ObjectTypeId,
    int ClassId,
    string Title,
    string FilePath,
    string FileHash,
    int? WorkflowId,
    int? WorkflowStateId,
    Dictionary<string, object> Properties);

public record MFilesObjectCreationResult(
    bool Success,
    int? ObjectId,
    string? ErrorMessage);

public record ProcessingJobDto(
    Guid Id,
    ProcessingStatus Status,
    string CorrelationId,
    string? ErrorMessage,
    int? MFilesObjectId,
    long? DurationMs);

public record DashboardSummaryDto(
    int EmailsProcessedToday,
    int AttachmentsExtractedToday,
    int DocumentsCreatedToday,
    int ErrorsToday,
    int DuplicatesToday,
    int SuppliersDetectedToday,
    int ClientsDetectedToday,
    double AverageProcessingTimeMs,
    IReadOnlyList<MailboxSyncStatusDto> MailboxStatuses);

public record MailboxSyncStatusDto(
    Guid MailboxId,
    string EmailAddress,
    DateTime? LastSyncDate,
    int ProcessedCount,
    int ErrorCount,
    bool IsActive);

public record ConnectionTestResponseDto(bool Success, string Message, int? UnreadCount);
