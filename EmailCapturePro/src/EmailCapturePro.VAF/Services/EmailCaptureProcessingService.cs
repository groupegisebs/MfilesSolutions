using System;
using System.Diagnostics;
using System.Linq;
using EmailCapturePro.VAF.Modules;
using EmailCapturePro.VAF.Models;
using EmailCapturePro.VAF.Services;
using MFiles.VAF.Common;
using MFilesAPI;

namespace EmailCapturePro.VAF.Services
{
	public class EmailCaptureProcessingService
	{
		private readonly VaultApplication _app;
		private readonly ConfiguratorService _configurator = new ConfiguratorService();

		public EmailCaptureProcessingService(VaultApplication app)
		{
			_app = app;
		}

		public void SyncMailbox(Vault vault, Guid mailboxId)
		{
			var config = _app.CurrentConfiguration;
			if (!config.Enabled)
				return;

			var repository = new VaultDataRepository();
			var store = repository.Load();
			var mailbox = store.Mailboxes.FirstOrDefault(m => m.Id == mailboxId);
			if (mailbox == null || !mailbox.IsActive)
				return;

			var provider = _configurator.NormalizeProvider(mailbox.Provider);
			if (!_configurator.IsConnectorEnabled(config, provider))
				return;

			if (!string.Equals(provider, "Imap", StringComparison.OrdinalIgnoreCase))
				return;

			var encryption = new SecretEncryption(config.EncryptionKey);
			var imap = new ImapEmailService();
			var classifier = new DocumentClassificationService();
			var partyDetector = new BusinessPartyDetectionService();
			var documentCreator = new MFilesDocumentCreator(config);
			var useClassification = _configurator.IsModuleEnabled(config, ModuleIds.Classification);
			var usePartyDetection = _configurator.IsModuleEnabled(config, ModuleIds.BusinessPartyDetection);
			var useDuplicateDetection = _configurator.IsModuleEnabled(config, ModuleIds.DuplicateDetection);

			foreach (var email in imap.FetchNewEmails(mailbox, encryption))
			{
				if (store.ProcessedMessageIds.Contains(email.MessageId))
					continue;

				foreach (var attachment in email.Attachments)
				{
					if (attachment.Content.Length > config.MaxAttachmentSizeBytes)
						continue;

					if (useDuplicateDetection && store.ProcessedHashes.Contains(attachment.FileHash))
					{
						AddJob(store, mailbox.Id, email, attachment, "Duplicate", null, "Hash déjà traité", 0);
						continue;
					}

					var stopwatch = Stopwatch.StartNew();
					try
					{
						var documentType = useClassification
							? classifier.Classify(email.Subject, email.BodyText, attachment.FileName)
							: "Unknown";

						var partyName = string.Empty;
						if (usePartyDetection)
						{
							var party = partyDetector.Detect(email.FromAddress, email.Subject, email.BodyText, store);
							partyName = party?.Name ?? string.Empty;
						}

						var objectId = documentCreator.CreateDocument(
							vault,
							$"{documentType}: {attachment.FileName}",
							attachment.Content,
							attachment.FileName,
							documentType,
							partyName,
							email.Subject,
							email.FromAddress,
							attachment.FileHash);

						if (useDuplicateDetection)
							store.ProcessedHashes.Add(attachment.FileHash);

						AddJob(store, mailbox.Id, email, attachment, "Completed", objectId, string.Empty, stopwatch.ElapsedMilliseconds, documentType, partyName);
					}
					catch (Exception ex)
					{
						AddJob(store, mailbox.Id, email, attachment, "Failed", null, ex.Message, stopwatch.ElapsedMilliseconds);
						SysUtils.ReportErrorToEventLog(ex);
					}
				}

				store.ProcessedMessageIds.Add(email.MessageId);
				imap.MarkAsProcessed(mailbox, encryption, email.MessageId);
			}

			mailbox.LastSyncDate = DateTime.UtcNow;
			repository.Save(store);
		}

		public void SyncAllMailboxes(Vault vault)
		{
			var store = new VaultDataRepository().Load();
			foreach (var mailbox in store.Mailboxes.Where(m => m.IsActive))
			{
				try
				{
					SyncMailbox(vault, mailbox.Id);
				}
				catch (Exception ex)
				{
					SysUtils.ReportErrorToEventLog(ex);
				}
			}
		}

		private static void AddJob(
			VaultDataStore store,
			Guid mailboxId,
			EmailBatchItem email,
			EmailAttachmentItem attachment,
			string status,
			int? objectId,
			string error,
			long durationMs,
			string documentType = "Unknown",
			string businessParty = "")
		{
			store.ProcessingJobs.Insert(0, new ProcessingJobModel
			{
				MailboxId = mailboxId,
				Status = status,
				EmailSubject = email.Subject,
				AttachmentFileName = attachment.FileName,
				FileHash = attachment.FileHash,
				MFilesObjectId = objectId,
				DocumentType = documentType,
				BusinessParty = businessParty,
				ErrorMessage = error,
				DurationMs = durationMs,
				CreatedAt = DateTime.UtcNow
			});

			if (store.ProcessingJobs.Count > 500)
				store.ProcessingJobs = store.ProcessingJobs.Take(500).ToList();
		}
	}
}
