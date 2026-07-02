using System;
using System.IO;
using EmailCapturePro.VAF.Services;
using MFiles.VAF;
using MFiles.VAF.AppTasks;
using MFiles.VAF.Common;
using MFiles.VAF.Extensions;
using MFilesAPI;

namespace EmailCapturePro.VAF
{
	public partial class VaultApplication
		: ConfigurableVaultApplicationBase<Configuration>
	{
		private const string UixPackageFileName = "EmailCapturePro.UIX.mfappx";

		[TaskQueue]
		public const string QueueId = "EmailCapturePro.VaultApplication";
		public const string EmailSyncTaskType = "EmailSync";

		protected override void InitializeApplication(Vault vault)
		{
			InstallUixApplication(vault);
			base.InitializeApplication(vault);
		}

		public override void StartOperations(Vault vaultPersistent)
		{
			base.StartOperations(vaultPersistent);

			if (Configuration.Enabled)
			{
				this.TaskQueueBackgroundOperationManager.EnsureBackgroundOperation(
					vaultPersistent,
					EmailSyncTaskType,
					TimeSpan.FromMinutes(Math.Max(1, Configuration.SyncIntervalMinutes)),
					RunEmailSync);
			}
		}

		[TaskProcessor(QueueId, EmailSyncTaskType)]
		public void ProcessEmailSync(ITaskProcessingJob<TaskDirective> job)
		{
			RunEmailSync(job.Vault);
		}

		private void RunEmailSync(Vault vault)
		{
			if (!Configuration.Enabled)
				return;

			new EmailCaptureProcessingService(this).SyncAllMailboxes(vault);
		}

		private void InstallUixApplication(Vault vault)
		{
			try
			{
				var appPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, UixPackageFileName);
				if (!File.Exists(appPath))
				{
					SysUtils.ReportToEventLog(
						$"Email Capture Pro: package UIX introuvable ({appPath}).",
						EventLogEntryType.Warning);
					return;
				}

				vault.CustomApplicationManagementOperations.InstallCustomApplication(appPath);
			}
			catch (Exception ex)
			{
				if (!MFUtils.IsMFilesAlreadyExistsError(ex))
				{
					SysUtils.ReportToEventLog(ex, "Email Capture Pro: échec installation UIX.");
				}
			}
		}
	}
}
