using System;
using System.Linq;
using EmailCapturePro.VAF.Models;
using EmailCapturePro.VAF.Services;
using MFiles.VAF.Common;
using MFiles.VAF.Configuration;
using MFiles.VAF.Extensions;
using MFilesAPI;
using Newtonsoft.Json;

namespace EmailCapturePro.VAF
{
	public partial class VaultApplication
	{
		[VaultExtensionMethod("EmailCapturePro_GetDashboardSummary", RequiredVaultAccess = MFVaultAccess.MFVaultAccessNone)]
		public string GetDashboardSummary(EventHandlerEnvironment env)
		{
			var store = new VaultDataRepository(env.Vault).Load();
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
			var store = new VaultDataRepository(env.Vault).Load();
			return JsonConvert.SerializeObject(store.Mailboxes);
		}

		[VaultExtensionMethod("EmailCapturePro_SaveMailbox", RequiredVaultAccess = MFVaultAccess.MFVaultAccessNone)]
		public string SaveMailbox(EventHandlerEnvironment env)
		{
			var mailbox = JsonConvert.DeserializeObject<MailboxModel>(env.Input ?? "{}");
			if (mailbox == null || string.IsNullOrWhiteSpace(mailbox.EmailAddress))
				return JsonConvert.SerializeObject(new { success = false, message = "Email requis." });

			var repository = new VaultDataRepository(env.Vault);
			var store = repository.Load();
			var encryption = new SecretEncryption(Configuration.EncryptionKey);

			if (mailbox.Id == Guid.Empty)
				mailbox.Id = Guid.NewGuid();

			if (!string.IsNullOrWhiteSpace(mailbox.ImapPasswordEncrypted) && !mailbox.ImapPasswordEncrypted.StartsWith("enc:"))
				mailbox.ImapPasswordEncrypted = "enc:" + encryption.Encrypt(mailbox.ImapPasswordEncrypted);

			var existing = store.Mailboxes.FirstOrDefault(m => m.Id == mailbox.Id);
			if (existing == null)
				store.Mailboxes.Add(mailbox);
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
			}

			repository.Save(store);
			return JsonConvert.SerializeObject(new { success = true, mailboxId = mailbox.Id });
		}

		[VaultExtensionMethod("EmailCapturePro_TestMailboxConnection", RequiredVaultAccess = MFVaultAccess.MFVaultAccessNone)]
		public string TestMailboxConnection(EventHandlerEnvironment env)
		{
			var mailboxId = Guid.Parse(env.Input ?? Guid.Empty.ToString());
			var store = new VaultDataRepository(env.Vault).Load();
			var mailbox = store.Mailboxes.FirstOrDefault(m => m.Id == mailboxId);
			if (mailbox == null)
				return JsonConvert.SerializeObject(new { success = false, message = "Boîte introuvable." });

			var result = new ImapEmailService().TestConnection(mailbox, new SecretEncryption(Configuration.EncryptionKey));
			return JsonConvert.SerializeObject(new { success = result.Success, message = result.Message, unreadCount = result.UnreadCount });
		}

		[VaultExtensionMethod("EmailCapturePro_SyncMailboxNow", RequiredVaultAccess = MFVaultAccess.MFVaultAccessNone)]
		public string SyncMailboxNow(EventHandlerEnvironment env)
		{
			var mailboxId = Guid.Parse(env.Input ?? Guid.Empty.ToString());
			new EmailCaptureProcessingService(this).SyncMailbox(env.Vault, mailboxId);
			return JsonConvert.SerializeObject(new { success = true });
		}

		[VaultExtensionMethod("EmailCapturePro_GetProcessingJobs", RequiredVaultAccess = MFVaultAccess.MFVaultAccessNone)]
		public string GetProcessingJobs(EventHandlerEnvironment env)
		{
			var store = new VaultDataRepository(env.Vault).Load();
			return JsonConvert.SerializeObject(store.ProcessingJobs.Take(100));
		}
	}
}
