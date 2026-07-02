using System;
using System.Linq;
using EmailCapturePro.VAF.Modules;
using EmailCapturePro.VAF.Models;
using EmailCapturePro.VAF.Services;
using MFiles.VAF;
using MFiles.VAF.Common;
using MFilesAPI;
using Newtonsoft.Json;

namespace EmailCapturePro.VAF
{
	public partial class VaultApplication
	{
		private readonly ConfiguratorService _configurator = new ConfiguratorService();

		[VaultExtensionMethod("EmailCapturePro_GetUxConfiguration", RequiredVaultAccess = MFVaultAccess.MFVaultAccessNone)]
		public string GetUxConfiguration(EventHandlerEnvironment env)
		{
			return JsonConvert.SerializeObject(_configurator.Build(Configuration));
		}

		[VaultExtensionMethod("EmailCapturePro_GetModuleDescriptors", RequiredVaultAccess = MFVaultAccess.MFVaultAccessNone)]
		public string GetModuleDescriptors(EventHandlerEnvironment env)
		{
			return JsonConvert.SerializeObject(_configurator.GetModuleDescriptors(Configuration));
		}

		[VaultExtensionMethod("EmailCapturePro_GetDashboardSummary", RequiredVaultAccess = MFVaultAccess.MFVaultAccessNone)]
		public string GetDashboardSummary(EventHandlerEnvironment env)
		{
			if (!_configurator.IsModuleEnabled(Configuration, ModuleIds.Dashboard))
				return JsonConvert.SerializeObject(new { disabled = true });

			var store = new VaultDataRepository().Load();
			var today = DateTime.UtcNow.Date;

			var jobsToday = store.ProcessingJobs.Where(j => j.CreatedAt >= today).ToList();
			var summary = new
			{
				emailsProcessedToday = jobsToday.Count(j => j.Status == "Completed"),
				attachmentsExtractedToday = jobsToday.Count,
				documentsCreatedToday = jobsToday.Count(j => j.MFilesObjectId.HasValue),
				errorsToday = jobsToday.Count(j => j.Status == "Failed"),
				duplicatesToday = jobsToday.Count(j => j.Status == "Duplicate"),
				mailboxStatuses = store.Mailboxes.Select(m => new
				{
					mailboxId = m.Id,
					emailAddress = m.EmailAddress,
					lastSyncDate = m.LastSyncDate,
					processedCount = store.ProcessingJobs.Count(j => j.MailboxId == m.Id && j.Status == "Completed"),
					errorCount = store.ProcessingJobs.Count(j => j.MailboxId == m.Id && j.Status == "Failed"),
					isActive = m.IsActive
				})
			};

			return JsonConvert.SerializeObject(summary);
		}

		[VaultExtensionMethod("EmailCapturePro_GetMailboxes", RequiredVaultAccess = MFVaultAccess.MFVaultAccessNone)]
		public string GetMailboxes(EventHandlerEnvironment env)
		{
			if (!_configurator.IsModuleEnabled(Configuration, ModuleIds.Mailboxes))
				return JsonConvert.SerializeObject(Array.Empty<MailboxModel>());

			var store = new VaultDataRepository().Load();
			return JsonConvert.SerializeObject(store.Mailboxes);
		}

		[VaultExtensionMethod("EmailCapturePro_SaveMailbox", RequiredVaultAccess = MFVaultAccess.MFVaultAccessNone)]
		public string SaveMailbox(EventHandlerEnvironment env)
		{
			if (!_configurator.IsModuleEnabled(Configuration, ModuleIds.Mailboxes))
				return JsonConvert.SerializeObject(new { success = false, message = "Module boîtes mail désactivé." });

			var mailbox = JsonConvert.DeserializeObject<MailboxModel>(env.Input ?? "{}");
			if (mailbox == null || string.IsNullOrWhiteSpace(mailbox.EmailAddress))
				return JsonConvert.SerializeObject(new { success = false, message = "Email requis." });

			mailbox.Provider = _configurator.NormalizeProvider(mailbox.Provider);
			if (!_configurator.IsConnectorEnabled(Configuration, mailbox.Provider))
				return JsonConvert.SerializeObject(new { success = false, message = $"Connecteur {mailbox.Provider} désactivé dans le configurateur." });

			var repository = new VaultDataRepository();
			var store = repository.Load();
			var encryption = new SecretEncryption(Configuration.EncryptionKey);

			if (mailbox.Id == Guid.Empty)
				mailbox.Id = Guid.NewGuid();

			if (!string.IsNullOrWhiteSpace(mailbox.ImapPasswordEncrypted) && !mailbox.ImapPasswordEncrypted.StartsWith("enc:"))
				mailbox.ImapPasswordEncrypted = "enc:" + encryption.Encrypt(mailbox.ImapPasswordEncrypted);

			var existing = store.Mailboxes.FirstOrDefault(m => m.Id == mailbox.Id);
			if (existing == null)
			{
				store.Mailboxes.Add(mailbox);
			}
			else
			{
				if (mailbox.ImapPasswordEncrypted.StartsWith("enc:"))
					existing.ImapPasswordEncrypted = mailbox.ImapPasswordEncrypted;
				existing.EmailAddress = mailbox.EmailAddress;
				existing.DisplayName = mailbox.DisplayName;
				existing.ImapHost = mailbox.ImapHost;
				existing.ImapPort = mailbox.ImapPort;
				existing.ImapUsername = mailbox.ImapUsername;
				existing.UseSsl = mailbox.UseSsl;
				existing.IsActive = mailbox.IsActive;
				existing.PollingIntervalMinutes = mailbox.PollingIntervalMinutes;
				existing.Provider = mailbox.Provider;
			}

			repository.Save(store);
			return JsonConvert.SerializeObject(new { success = true, mailboxId = mailbox.Id });
		}

		[VaultExtensionMethod("EmailCapturePro_TestMailboxConnection", RequiredVaultAccess = MFVaultAccess.MFVaultAccessNone)]
		public string TestMailboxConnection(EventHandlerEnvironment env)
		{
			if (!_configurator.IsModuleEnabled(Configuration, ModuleIds.Mailboxes))
				return JsonConvert.SerializeObject(new { success = false, message = "Module boîtes mail désactivé." });

			var mailboxId = Guid.Parse(env.Input ?? Guid.Empty.ToString());
			var store = new VaultDataRepository().Load();
			var mailbox = store.Mailboxes.FirstOrDefault(m => m.Id == mailboxId);
			if (mailbox == null)
				return JsonConvert.SerializeObject(new { success = false, message = "Boîte introuvable." });

			if (!_configurator.IsConnectorEnabled(Configuration, mailbox.Provider))
				return JsonConvert.SerializeObject(new { success = false, message = $"Connecteur {mailbox.Provider} désactivé." });

			if (!string.Equals(_configurator.NormalizeProvider(mailbox.Provider), "Imap", StringComparison.OrdinalIgnoreCase))
				return JsonConvert.SerializeObject(new { success = false, message = "Test connexion disponible pour IMAP uniquement (MVP)." });

			var result = new ImapEmailService().TestConnection(mailbox, new SecretEncryption(Configuration.EncryptionKey));
			return JsonConvert.SerializeObject(new { success = result.Success, message = result.Message, unreadCount = result.UnreadCount });
		}

		[VaultExtensionMethod("EmailCapturePro_SyncMailboxNow", RequiredVaultAccess = MFVaultAccess.MFVaultAccessNone)]
		public string SyncMailboxNow(EventHandlerEnvironment env)
		{
			if (!_configurator.IsModuleEnabled(Configuration, ModuleIds.ManualSync))
				return JsonConvert.SerializeObject(new { success = false, message = "Synchronisation manuelle désactivée." });

			var mailboxId = Guid.Parse(env.Input ?? Guid.Empty.ToString());
			new EmailCaptureProcessingService(this).SyncMailbox(env.Vault, mailboxId);
			return JsonConvert.SerializeObject(new { success = true });
		}

		[VaultExtensionMethod("EmailCapturePro_GetProcessingJobs", RequiredVaultAccess = MFVaultAccess.MFVaultAccessNone)]
		public string GetProcessingJobs(EventHandlerEnvironment env)
		{
			if (!_configurator.IsModuleEnabled(Configuration, ModuleIds.ProcessingHistory))
				return JsonConvert.SerializeObject(Array.Empty<ProcessingJobModel>());
			var store = new VaultDataRepository().Load();
			return JsonConvert.SerializeObject(store.ProcessingJobs.Take(100));
		}
	}
}
