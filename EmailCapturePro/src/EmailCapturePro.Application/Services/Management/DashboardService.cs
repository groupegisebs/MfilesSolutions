using EmailCapturePro.Application.DTOs;
using EmailCapturePro.Application.Services;
using EmailCapturePro.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EmailCapturePro.Application.Services.Management;

public class DashboardService : IDashboardService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;

    public DashboardService(IApplicationDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken)
    {
        var today = DateTime.UtcNow.Date;
        var tenantId = _tenantContext.TenantId;

        var jobsToday = _db.ProcessingJobs.Where(j => j.TenantId == tenantId && j.CreatedAt >= today);

        var emailsProcessedToday = await jobsToday
            .Where(j => j.Status == ProcessingStatus.Completed)
            .Select(j => j.EmailMessageId)
            .Distinct()
            .CountAsync(cancellationToken);

        var attachmentsExtractedToday = await jobsToday
            .Where(j => j.EmailAttachmentId != null && j.Status == ProcessingStatus.Completed)
            .CountAsync(cancellationToken);

        var documentsCreatedToday = await jobsToday
            .CountAsync(j => j.MFilesObjectId != null && j.Status == ProcessingStatus.Completed, cancellationToken);

        var errorsToday = await jobsToday.CountAsync(j => j.Status == ProcessingStatus.Failed, cancellationToken);
        var duplicatesToday = await jobsToday.CountAsync(j => j.Status == ProcessingStatus.Duplicate, cancellationToken);

        var suppliersDetectedToday = await _db.ProcessingLogs
            .Where(l => l.CreatedAt >= today && l.Step == "PartyDetection" && l.Message.Contains("Supplier"))
            .CountAsync(cancellationToken);

        var clientsDetectedToday = await _db.ProcessingLogs
            .Where(l => l.CreatedAt >= today && l.Step == "PartyDetection" && l.Message.Contains("Client"))
            .CountAsync(cancellationToken);

        var avgDuration = await jobsToday
            .Where(j => j.DurationMs.HasValue)
            .AverageAsync(j => (double?)j.DurationMs, cancellationToken) ?? 0;

        var mailboxStatuses = await _db.MailboxConfigurations
            .Where(m => m.TenantId == tenantId)
            .Select(m => new MailboxSyncStatusDto(
                m.Id,
                m.EmailAddress,
                m.LastSyncDate,
                m.ProcessingJobs.Count(j => j.Status == ProcessingStatus.Completed),
                m.ProcessingJobs.Count(j => j.Status == ProcessingStatus.Failed),
                m.IsActive))
            .ToListAsync(cancellationToken);

        return new DashboardSummaryDto(
            emailsProcessedToday,
            attachmentsExtractedToday,
            documentsCreatedToday,
            errorsToday,
            duplicatesToday,
            suppliersDetectedToday,
            clientsDetectedToday,
            avgDuration,
            mailboxStatuses);
    }
}
