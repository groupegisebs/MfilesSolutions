using System;
using System.IO;
using EmailCapturePro.VAF.Services;
using MFiles.VAF;
using MFiles.VAF.AppTasks;
using MFiles.VAF.Common;
using MFiles.VAF.Configuration;
using MFiles.VAF.Extensions;
using MFiles.VAF.Extensions.Dashboards;
using MFilesAPI;

namespace EmailCapturePro.VAF
{
	public partial class VaultApplication
		: ConfigurableVaultApplicationBase<Configuration>
	{
		private const string UixPackageFileName = "EmailCapturePro.UIX.mfappx";

		public VaultApplication()
		{
			AppTaskManager.RegisterTaskType<EmailSyncTaskQueue>();
		}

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
				ScheduleEmailSync(vaultPersistent);
			}
		}

		protected override void OnConfigurationUpdated(
			IConfigurationRequestContext context,
			ClientOperations clientOps,
			Configuration oldConfiguration)
		{
			base.OnConfigurationUpdated(context, clientOps, oldConfiguration);

			if (Configuration.Enabled)
			{
				ScheduleEmailSync(context.Vault);
			}
		}

		protected override CustomDashboardUI CreateCustomDashboardUI(IConfigurationRequestContext context)
		{
			return new EmailCaptureDashboard(this, context);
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

		private void ScheduleEmailSync(Vault vault)
		{
			var interval = Math.Max(1, Configuration.SyncIntervalMinutes);
			AppTaskManager.ScheduleTask<EmailSyncTaskQueue>(
				vault,
				TimeSpan.FromMinutes(interval),
				new EmailSyncTaskDirective());
		}
	}
}
