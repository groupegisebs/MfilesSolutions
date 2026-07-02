using EmailCapturePro.Application.DTOs;
using EmailCapturePro.Application.Services;
using EmailCapturePro.Domain.Enums;
using EmailCapturePro.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmailCapturePro.Api.Controllers;

[ApiController]
[Route("api/processing-jobs")]
public class ProcessingJobsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;

    public ProcessingJobsController(ApplicationDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProcessingJobResponseDto>>> GetAll(
        [FromQuery] ProcessingStatus? status,
        [FromQuery] int take = 50,
        CancellationToken cancellationToken = default)
    {
        var query = _db.ProcessingJobs
            .Include(j => j.EmailMessage)
            .Include(j => j.EmailAttachment)
            .Where(j => j.TenantId == _tenantContext.TenantId);

        if (status.HasValue)
            query = query.Where(j => j.Status == status.Value);

        var jobs = await query
            .OrderByDescending(j => j.CreatedAt)
            .Take(Math.Clamp(take, 1, 200))
            .Select(j => new ProcessingJobResponseDto(
                j.Id,
                j.MailboxConfigurationId,
                j.Status,
                j.CorrelationId,
                j.RetryCount,
                j.ErrorMessage,
                j.MFilesObjectId,
                j.StartedAt,
                j.CompletedAt,
                j.DurationMs,
                j.EmailMessage != null ? j.EmailMessage.Subject : null,
                j.EmailAttachment != null ? j.EmailAttachment.FileName : null))
            .ToListAsync(cancellationToken);

        return Ok(jobs);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<object>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var job = await _db.ProcessingJobs
            .Include(j => j.Logs)
            .Include(j => j.EmailMessage)
            .Include(j => j.EmailAttachment)
            .FirstOrDefaultAsync(j => j.Id == id && j.TenantId == _tenantContext.TenantId, cancellationToken);

        if (job is null) return NotFound();

        return Ok(new
        {
            Job = new ProcessingJobResponseDto(
                job.Id, job.MailboxConfigurationId, job.Status, job.CorrelationId,
                job.RetryCount, job.ErrorMessage, job.MFilesObjectId,
                job.StartedAt, job.CompletedAt, job.DurationMs,
                job.EmailMessage?.Subject, job.EmailAttachment?.FileName),
            Logs = job.Logs.OrderBy(l => l.CreatedAt).Select(l => new
            {
                l.Step,
                l.Level,
                l.Message,
                l.MetadataJson,
                l.CreatedAt
            })
        });
    }
}
