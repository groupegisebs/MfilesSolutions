using EmailCapturePro.Application.Abstractions;
using EmailCapturePro.Application.DTOs;
using EmailCapturePro.Application.Services;
using EmailCapturePro.Domain.Entities;
using EmailCapturePro.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EmailCapturePro.Infrastructure.Repositories;

public class MailboxRepository : IMailboxRepository
{
    private readonly ApplicationDbContext _db;
    private readonly ISecretEncryptionService _encryption;

    public MailboxRepository(ApplicationDbContext db, ISecretEncryptionService encryption)
    {
        _db = db;
        _encryption = encryption;
    }

    public Task<MailboxConfiguration?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _db.MailboxConfigurations.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<IReadOnlyList<MailboxConfiguration>> GetActiveMailboxesAsync(CancellationToken cancellationToken) =>
        _db.MailboxConfigurations.Where(m => m.IsActive).ToListAsync(cancellationToken)
            .ContinueWith(t => (IReadOnlyList<MailboxConfiguration>)t.Result, cancellationToken);

    public async Task<MailboxConfigurationDto?> GetDtoByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await GetByIdAsync(id, cancellationToken);
        return entity is null ? null : Map(entity);
    }

    private MailboxConfigurationDto Map(MailboxConfiguration entity) => new(
        entity.Id, entity.TenantId, entity.Provider, entity.EmailAddress, entity.IsActive,
        entity.PollingIntervalMinutes, entity.LastSyncDate,
        entity.OAuthTenantId, entity.OAuthClientId,
        entity.OAuthClientSecretEncrypted is null ? null : _encryption.Decrypt(entity.OAuthClientSecretEncrypted),
        entity.RefreshTokenEncrypted is null ? null : _encryption.Decrypt(entity.RefreshTokenEncrypted),
        entity.ImapHost, entity.ImapPort, entity.ImapUsername,
        entity.ImapPasswordEncrypted is null ? null : _encryption.Decrypt(entity.ImapPasswordEncrypted),
        entity.UseSsl, entity.DefaultMFilesVault, entity.ProcessedFolderName);
}

public class ProcessingJobRepository : IProcessingJobRepository
{
    private readonly ApplicationDbContext _db;

    public ProcessingJobRepository(ApplicationDbContext db) => _db = db;

    public Task<ProcessingJob?> GetByIdempotencyKeyAsync(string key, CancellationToken cancellationToken) =>
        _db.ProcessingJobs.FirstOrDefaultAsync(j => j.IdempotencyKey == key, cancellationToken);

    public async Task AddAsync(ProcessingJob job, CancellationToken cancellationToken)
    {
        await _db.ProcessingJobs.AddAsync(job, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        _db.SaveChangesAsync(cancellationToken);

    public async Task AddLogAsync(ProcessingLog log, CancellationToken cancellationToken)
    {
        await _db.ProcessingLogs.AddAsync(log, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateJobAsync(ProcessingJob job, CancellationToken cancellationToken)
    {
        _db.ProcessingJobs.Update(job);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<IReadOnlyList<ProcessingJob>> GetRecentJobsAsync(int take, CancellationToken cancellationToken) =>
        _db.ProcessingJobs
            .Include(j => j.EmailMessage)
            .Include(j => j.EmailAttachment)
            .OrderByDescending(j => j.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken)
            .ContinueWith(t => (IReadOnlyList<ProcessingJob>)t.Result, cancellationToken);

    public Task<ProcessingJob?> GetByIdWithLogsAsync(Guid id, CancellationToken cancellationToken) =>
        _db.ProcessingJobs.Include(j => j.Logs).FirstOrDefaultAsync(j => j.Id == id, cancellationToken);
}

public class EmailMessageRepository : IEmailMessageRepository
{
    private readonly ApplicationDbContext _db;

    public EmailMessageRepository(ApplicationDbContext db) => _db = db;

    public Task<bool> ExistsByExternalIdAsync(Guid mailboxId, string externalMessageId, CancellationToken cancellationToken) =>
        _db.EmailMessages.AnyAsync(e => e.MailboxConfigurationId == mailboxId && e.ExternalMessageId == externalMessageId, cancellationToken);

    public async Task AddAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        await _db.EmailMessages.AddAsync(message, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public class CaptureRuleRepository : ICaptureRuleRepository
{
    private readonly ApplicationDbContext _db;

    public CaptureRuleRepository(ApplicationDbContext db) => _db = db;

    public Task<IReadOnlyList<CaptureRule>> GetActiveRulesAsync(Guid tenantId, CancellationToken cancellationToken) =>
        _db.CaptureRules
            .Where(r => r.TenantId == tenantId && r.IsActive)
            .OrderBy(r => r.Priority)
            .ToListAsync(cancellationToken)
            .ContinueWith(t => (IReadOnlyList<CaptureRule>)t.Result, cancellationToken);
}

public class BusinessPartyRepository : IBusinessPartyRepository
{
    private readonly ApplicationDbContext _db;

    public BusinessPartyRepository(ApplicationDbContext db) => _db = db;

    public Task<IReadOnlyList<BusinessParty>> GetActivePartiesAsync(Guid tenantId, CancellationToken cancellationToken) =>
        _db.BusinessParties
            .Where(p => p.TenantId == tenantId && p.IsActive)
            .ToListAsync(cancellationToken)
            .ContinueWith(t => (IReadOnlyList<BusinessParty>)t.Result, cancellationToken);
}

public class MFilesMappingRepository : IMFilesMappingRepository
{
    private readonly ApplicationDbContext _db;

    public MFilesMappingRepository(ApplicationDbContext db) => _db = db;

    public async Task<MFilesMapping?> FindMappingAsync(Guid tenantId, Domain.Enums.DocumentType documentType, Domain.Enums.BusinessPartyType? partyType, CancellationToken cancellationToken)
    {
        var specific = await _db.MFilesMappings
            .Where(m => m.TenantId == tenantId && m.DocumentType == documentType && m.BusinessPartyType == partyType)
            .FirstOrDefaultAsync(cancellationToken);
        if (specific is not null) return specific;

        return await _db.MFilesMappings
            .Where(m => m.TenantId == tenantId && m.DocumentType == documentType)
            .FirstOrDefaultAsync(cancellationToken)
            ?? await _db.MFilesMappings
                .Where(m => m.TenantId == tenantId && m.IsDefault)
                .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<IReadOnlyList<MFilesMapping>> GetAllAsync(Guid tenantId, CancellationToken cancellationToken) =>
        _db.MFilesMappings.Where(m => m.TenantId == tenantId).ToListAsync(cancellationToken)
            .ContinueWith(t => (IReadOnlyList<MFilesMapping>)t.Result, cancellationToken);
}
