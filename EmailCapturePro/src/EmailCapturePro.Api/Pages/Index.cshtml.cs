using EmailCapturePro.Application.DTOs;
using EmailCapturePro.Application.Services;
using EmailCapturePro.Domain.Enums;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace EmailCapturePro.Api.Pages;

public class IndexModel : PageModel
{
    private readonly IDashboardService _dashboardService;
    private readonly IProcessingJobRepository _jobRepository;

    public IndexModel(IDashboardService dashboardService, IProcessingJobRepository jobRepository)
    {
        _dashboardService = dashboardService;
        _jobRepository = jobRepository;
    }

    public DashboardSummaryDto Summary { get; private set; } = new(0, 0, 0, 0, 0, 0, 0, 0, []);
    public IReadOnlyList<ProcessingJobResponseDto> RecentJobs { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Summary = await _dashboardService.GetSummaryAsync(cancellationToken);
        var jobs = await _jobRepository.GetRecentJobsAsync(20, cancellationToken);
        RecentJobs = jobs.Select(j => new ProcessingJobResponseDto(
            j.Id, j.MailboxConfigurationId, j.Status, j.CorrelationId, j.RetryCount,
            j.ErrorMessage, j.MFilesObjectId, j.StartedAt, j.CompletedAt, j.DurationMs,
            j.EmailMessage?.Subject, j.EmailAttachment?.FileName)).ToList();
    }

    public string StatusBadge(ProcessingStatus status) => status switch
    {
        ProcessingStatus.Completed => "success",
        ProcessingStatus.Failed => "danger",
        ProcessingStatus.Duplicate => "warning",
        ProcessingStatus.Ignored => "secondary",
        ProcessingStatus.Processing => "info",
        _ => "light"
    };
}
