using System;
using EmailCapturePro.VAF.Services;
using MFiles.VAF.AppTasks;
using MFiles.VAF.Common;
using MFilesAPI;

namespace EmailCapturePro.VAF
{
	[TaskQueue]
	public class EmailSyncTaskQueue : TaskProcessor<EmailSyncTaskDirective>
	{
		public override bool ProcessTaskQueue(TaskQueue taskQueue, TaskDirective directive)
		{
			try
			{
				var vault = taskQueue.Vault;
				var app = SysUtils.GetVaultApplication<VaultApplication>(vault);
				if (app?.Configuration?.Enabled != true)
					return true;

				new EmailCaptureProcessingService(app).SyncAllMailboxes(vault);

				var interval = Math.Max(1, app.Configuration.SyncIntervalMinutes);
				app.AppTaskManager.ScheduleTask<EmailSyncTaskQueue>(
					vault,
					TimeSpan.FromMinutes(interval),
					new EmailSyncTaskDirective());
			}
			catch (Exception ex)
			{
				SysUtils.ReportToEventLog(ex, "Email Capture Pro: erreur tâche de synchronisation.");
			}

			return true;
		}
	}

	public class EmailSyncTaskDirective : TaskDirective
	{
	}
}
