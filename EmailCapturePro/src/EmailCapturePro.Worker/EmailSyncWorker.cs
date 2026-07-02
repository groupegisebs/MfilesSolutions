using EmailCapturePro.Application;
using EmailCapturePro.Application.Abstractions;
using EmailCapturePro.Application.Options;
using EmailCapturePro.Application.Services;
using EmailCapturePro.Infrastructure;
using EmailCapturePro.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Serilog;

namespace EmailCapturePro.Worker;

public class EmailSyncWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly SyncWorkerOptions _options;
    private readonly ILogger<EmailSyncWorker> _logger;

    public EmailSyncWorker(
        IServiceProvider serviceProvider,
        IOptions<SyncWorkerOptions> options,
        ILogger<EmailSyncWorker> logger)
    {
        _serviceProvider = serviceProvider;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Email sync worker started. Poll interval: {Seconds}s", _options.DefaultPollingIntervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SyncAllMailboxesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error in email sync worker loop");
            }

            await Task.Delay(TimeSpan.FromSeconds(_options.DefaultPollingIntervalSeconds), stoppingToken);
        }
    }

    private async Task SyncAllMailboxesAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var pipeline = scope.ServiceProvider.GetRequiredService<IEmailProcessingPipeline>();
        var tenantContext = (TenantContext)scope.ServiceProvider.GetRequiredService<ITenantContext>();

        var mailboxes = await db.MailboxConfigurations
            .Include(m => m.Tenant)
            .Where(m => m.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var mailbox in mailboxes)
        {
            if (mailbox.LastSyncDate.HasValue &&
                mailbox.LastSyncDate.Value.AddMinutes(mailbox.PollingIntervalMinutes) > DateTime.UtcNow)
            {
                continue;
            }

            tenantContext.TenantId = mailbox.TenantId;
            _logger.LogInformation("Syncing mailbox {Email}", mailbox.EmailAddress);

            try
            {
                await pipeline.ProcessMailboxAsync(mailbox.Id, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed syncing mailbox {MailboxId}", mailbox.Id);
            }
        }
    }
}
