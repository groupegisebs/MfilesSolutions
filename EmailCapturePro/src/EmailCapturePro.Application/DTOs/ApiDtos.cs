using System.ComponentModel.DataAnnotations;
using EmailCapturePro.Domain.Enums;

namespace EmailCapturePro.Application.DTOs;

public record CreateMailboxRequest(
    [Required] EmailProvider Provider,
    [Required][EmailAddress] string EmailAddress,
    string? DisplayName,
    int PollingIntervalMinutes = 5,
    string? DefaultMFilesVault = null,
    string? ImapHost = null,
    int? ImapPort = 993,
    string? ImapUsername = null,
    string? ImapPassword = null,
    bool UseSsl = true,
    string? OAuthTenantId = null,
    string? OAuthClientId = null,
    string? OAuthClientSecret = null,
    string? RefreshToken = null);

public record UpdateMailboxRequest(
    string? DisplayName,
    bool? IsActive,
    int? PollingIntervalMinutes,
    string? DefaultMFilesVault,
    string? ImapHost,
    int? ImapPort,
    string? ImapUsername,
    string? ImapPassword,
    bool? UseSsl,
    string? OAuthTenantId,
    string? OAuthClientId,
    string? OAuthClientSecret,
    string? RefreshToken);

public record MailboxResponseDto(
    Guid Id,
    EmailProvider Provider,
    string EmailAddress,
    string DisplayName,
    bool IsActive,
    int PollingIntervalMinutes,
    DateTime? LastSyncDate,
    string DefaultMFilesVault,
    string? ImapHost,
    int? ImapPort,
    string? ImapUsername,
    bool UseSsl,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record CreateCaptureRuleRequest(
    [Required] string Name,
    int Priority,
    DocumentType TargetDocumentType,
    string? SubjectContains,
    string? BodyContains,
    string? SenderContains,
    string? FileNamePattern,
    string? SenderDomain,
    string? KeywordsJson);

public record CaptureRuleResponseDto(
    Guid Id,
    string Name,
    int Priority,
    bool IsActive,
    DocumentType TargetDocumentType,
    string? SubjectContains,
    string? BodyContains,
    string? SenderContains,
    string? FileNamePattern,
    string? SenderDomain);

public record CreateMFilesMappingRequest(
    [Required] string Name,
    [Required] string VaultId,
    int ObjectTypeId,
    int ClassId,
    int? WorkflowId,
    int? WorkflowStateId,
    DocumentType? DocumentType,
    BusinessPartyType? BusinessPartyType,
    string PropertiesJson,
    bool IsDefault);

public record MFilesMappingResponseDto(
    Guid Id,
    string Name,
    string VaultId,
    int ObjectTypeId,
    int ClassId,
    int? WorkflowId,
    int? WorkflowStateId,
    DocumentType? DocumentType,
    BusinessPartyType? BusinessPartyType,
    bool IsDefault);

public record ProcessingJobResponseDto(
    Guid Id,
    Guid MailboxConfigurationId,
    ProcessingStatus Status,
    string CorrelationId,
    int RetryCount,
    string? ErrorMessage,
    int? MFilesObjectId,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    long? DurationMs,
    string? EmailSubject,
    string? AttachmentFileName);

public record CreateBusinessPartyRequest(
    [Required] string Name,
    BusinessPartyType Type,
    string EmailDomains,
    string KnownEmails,
    string Keywords,
    int? MFilesObjectId);

public record BusinessPartyResponseDto(
    Guid Id,
    string Name,
    BusinessPartyType Type,
    string EmailDomains,
    string KnownEmails,
    string Keywords,
    int? MFilesObjectId,
    bool IsActive);
