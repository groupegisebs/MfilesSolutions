using EmailCapturePro.Application.Abstractions;
using EmailCapturePro.Application.DTOs;
using EmailCapturePro.Application.Services;
using EmailCapturePro.Domain.Entities;
using EmailCapturePro.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EmailCapturePro.Application.Services.Management;

public interface IMailboxService
{
    Task<IReadOnlyList<MailboxResponseDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<MailboxResponseDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<MailboxResponseDto> CreateAsync(CreateMailboxRequest request, CancellationToken cancellationToken);
    Task<MailboxResponseDto?> UpdateAsync(Guid id, UpdateMailboxRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
    Task<ConnectionTestResponseDto> TestConnectionAsync(Guid id, CancellationToken cancellationToken);
    Task SyncNowAsync(Guid id, CancellationToken cancellationToken);
}

public class MailboxService : IMailboxService
{
    private readonly IApplicationDbContext _db;
    private readonly ISecretEncryptionService _encryption;
    private readonly IEmailConnectorFactory _connectorFactory;
    private readonly IEmailProcessingPipeline _pipeline;
    private readonly ITenantContext _tenantContext;

    public MailboxService(
        IApplicationDbContext db,
        ISecretEncryptionService encryption,
        IEmailConnectorFactory connectorFactory,
        IEmailProcessingPipeline pipeline,
        ITenantContext tenantContext)
    {
        _db = db;
        _encryption = encryption;
        _connectorFactory = connectorFactory;
        _pipeline = pipeline;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<MailboxResponseDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _db.MailboxConfigurations
            .Where(m => m.TenantId == _tenantContext.TenantId)
            .OrderBy(m => m.EmailAddress)
            .Select(MapToResponse)
            .ToListAsync(cancellationToken);
    }

    public async Task<MailboxResponseDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _db.MailboxConfigurations
            .Where(m => m.Id == id && m.TenantId == _tenantContext.TenantId)
            .Select(MapToResponse)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<MailboxResponseDto> CreateAsync(CreateMailboxRequest request, CancellationToken cancellationToken)
    {
        var entity = new MailboxConfiguration
        {
            TenantId = _tenantContext.TenantId,
            Provider = request.Provider,
            EmailAddress = request.EmailAddress,
            DisplayName = request.DisplayName ?? request.EmailAddress,
            PollingIntervalMinutes = request.PollingIntervalMinutes,
            DefaultMFilesVault = request.DefaultMFilesVault ?? string.Empty,
            ImapHost = request.ImapHost,
            ImapPort = request.ImapPort,
            ImapUsername = request.ImapUsername ?? request.EmailAddress,
            ImapPasswordEncrypted = string.IsNullOrWhiteSpace(request.ImapPassword) ? null : _encryption.Encrypt(request.ImapPassword),
            UseSsl = request.UseSsl,
            OAuthTenantId = request.OAuthTenantId,
            OAuthClientId = request.OAuthClientId,
            OAuthClientSecretEncrypted = string.IsNullOrWhiteSpace(request.OAuthClientSecret) ? null : _encryption.Encrypt(request.OAuthClientSecret),
            RefreshTokenEncrypted = string.IsNullOrWhiteSpace(request.RefreshToken) ? null : _encryption.Encrypt(request.RefreshToken)
        };

        _db.MailboxConfigurations.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return MapEntity(entity);
    }

    public async Task<MailboxResponseDto?> UpdateAsync(Guid id, UpdateMailboxRequest request, CancellationToken cancellationToken)
    {
        var entity = await _db.MailboxConfigurations
            .FirstOrDefaultAsync(m => m.Id == id && m.TenantId == _tenantContext.TenantId, cancellationToken);
        if (entity is null) return null;

        if (request.DisplayName is not null) entity.DisplayName = request.DisplayName;
        if (request.IsActive.HasValue) entity.IsActive = request.IsActive.Value;
        if (request.PollingIntervalMinutes.HasValue) entity.PollingIntervalMinutes = request.PollingIntervalMinutes.Value;
        if (request.DefaultMFilesVault is not null) entity.DefaultMFilesVault = request.DefaultMFilesVault;
        if (request.ImapHost is not null) entity.ImapHost = request.ImapHost;
        if (request.ImapPort.HasValue) entity.ImapPort = request.ImapPort;
        if (request.ImapUsername is not null) entity.ImapUsername = request.ImapUsername;
        if (!string.IsNullOrWhiteSpace(request.ImapPassword)) entity.ImapPasswordEncrypted = _encryption.Encrypt(request.ImapPassword);
        if (request.UseSsl.HasValue) entity.UseSsl = request.UseSsl.Value;
        if (request.OAuthTenantId is not null) entity.OAuthTenantId = request.OAuthTenantId;
        if (request.OAuthClientId is not null) entity.OAuthClientId = request.OAuthClientId;
        if (!string.IsNullOrWhiteSpace(request.OAuthClientSecret)) entity.OAuthClientSecretEncrypted = _encryption.Encrypt(request.OAuthClientSecret);
        if (!string.IsNullOrWhiteSpace(request.RefreshToken)) entity.RefreshTokenEncrypted = _encryption.Encrypt(request.RefreshToken);
        entity.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return MapEntity(entity);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _db.MailboxConfigurations
            .FirstOrDefaultAsync(m => m.Id == id && m.TenantId == _tenantContext.TenantId, cancellationToken);
        if (entity is null) return false;

        _db.MailboxConfigurations.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<ConnectionTestResponseDto> TestConnectionAsync(Guid id, CancellationToken cancellationToken)
    {
        var dto = await GetMailboxDtoAsync(id, cancellationToken);
        if (dto is null) return new ConnectionTestResponseDto(false, "Mailbox not found", null);

        var connector = _connectorFactory.GetConnector(dto.Provider);
        var result = await connector.TestConnectionAsync(dto, cancellationToken);
        return new ConnectionTestResponseDto(result.Success, result.Message, result.UnreadCount);
    }

    public async Task SyncNowAsync(Guid id, CancellationToken cancellationToken)
    {
        await _pipeline.ProcessMailboxAsync(id, cancellationToken);
    }

    private async Task<MailboxConfigurationDto?> GetMailboxDtoAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _db.MailboxConfigurations
            .FirstOrDefaultAsync(m => m.Id == id && m.TenantId == _tenantContext.TenantId, cancellationToken);
        return entity is null ? null : MapToDto(entity);
    }

    private MailboxConfigurationDto MapToDto(MailboxConfiguration entity) => new(
        entity.Id,
        entity.TenantId,
        entity.Provider,
        entity.EmailAddress,
        entity.IsActive,
        entity.PollingIntervalMinutes,
        entity.LastSyncDate,
        entity.OAuthTenantId,
        entity.OAuthClientId,
        entity.OAuthClientSecretEncrypted is null ? null : _encryption.Decrypt(entity.OAuthClientSecretEncrypted),
        entity.RefreshTokenEncrypted is null ? null : _encryption.Decrypt(entity.RefreshTokenEncrypted),
        entity.ImapHost,
        entity.ImapPort,
        entity.ImapUsername,
        entity.ImapPasswordEncrypted is null ? null : _encryption.Decrypt(entity.ImapPasswordEncrypted),
        entity.UseSsl,
        entity.DefaultMFilesVault,
        entity.ProcessedFolderName);

    private static MailboxResponseDto MapEntity(MailboxConfiguration entity) => new(
        entity.Id, entity.Provider, entity.EmailAddress, entity.DisplayName, entity.IsActive,
        entity.PollingIntervalMinutes, entity.LastSyncDate, entity.DefaultMFilesVault,
        entity.ImapHost, entity.ImapPort, entity.ImapUsername, entity.UseSsl,
        entity.CreatedAt, entity.UpdatedAt);

    private static readonly System.Linq.Expressions.Expression<Func<MailboxConfiguration, MailboxResponseDto>> MapToResponse = m => new MailboxResponseDto(
        m.Id, m.Provider, m.EmailAddress, m.DisplayName, m.IsActive,
        m.PollingIntervalMinutes, m.LastSyncDate, m.DefaultMFilesVault,
        m.ImapHost, m.ImapPort, m.ImapUsername, m.UseSsl,
        m.CreatedAt, m.UpdatedAt);
}

public interface IApplicationDbContext
{
    DbSet<Tenant> Tenants { get; }
    DbSet<MailboxConfiguration> MailboxConfigurations { get; }
    DbSet<EmailMessage> EmailMessages { get; }
    DbSet<EmailAttachment> EmailAttachments { get; }
    DbSet<CaptureRule> CaptureRules { get; }
    DbSet<MFilesMapping> MFilesMappings { get; }
    DbSet<BusinessParty> BusinessParties { get; }
    DbSet<ProcessingJob> ProcessingJobs { get; }
    DbSet<ProcessingLog> ProcessingLogs { get; }
    DbSet<AuditLog> AuditLogs { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
