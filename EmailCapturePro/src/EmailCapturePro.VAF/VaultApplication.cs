using System;
using System.IO;
using EmailCapturePro.VAF.Modules;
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

		internal Configuration CurrentConfiguration => this.Configuration;

		/// <summary>
		/// Appelé lors de l'installation de l'application serveur dans le coffre (appdef install="Install").
		/// Installe aussi le package UIX enfant.
		/// </summary>
		public override void Install(Vault vault)
		{
			base.Install(vault);
			InstallUixApplication(vault);
		}

		protected override void InitializeApplication(Vault vault)
		{
			InstallUixApplication(vault);
			base.InitializeApplication(vault);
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

			if (!new ConfiguratorService().IsModuleEnabled(Configuration, ModuleIds.AutomaticSync))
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
						System.Diagnostics.EventLogEntryType.Warning);
					return;
				}

				vault.CustomApplicationManagementOperations.InstallCustomApplication(appPath);
			}
			catch (Exception ex)
			{
				if (!MFUtils.IsMFilesAlreadyExistsError(ex))
				{
					SysUtils.ReportErrorToEventLog(ex);
				}
			}
		}
	}
}
