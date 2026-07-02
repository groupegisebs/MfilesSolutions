using System;
using System.Diagnostics;
using System.Linq;
using EmailCapturePro.VAF.Models;
using MFiles.VAF.Common;
using MFilesAPI;

namespace EmailCapturePro.VAF.Services
{
	public class EmailCaptureProcessingService
	{
		private readonly VaultApplication _app;

		public EmailCaptureProcessingService(VaultApplication app)
		{
			_app = app;
		}

		public void SyncMailbox(Vault vault, Guid mailboxId)
		{
			var config = _app.Configuration;
			if (!config.Enabled)
				return;

			var repository = new VaultDataRepository(vault);
			var store = repository.Load();
			var mailbox = store.Mailboxes.FirstOrDefault(m => m.Id == mailboxId);
			if (mailbox == null || !mailbox.IsActive)
				return;

			var encryption = new SecretEncryption(config.EncryptionKey);
			var imap = new ImapEmailService();
			var classifier = new DocumentClassificationService();
			var partyDetector = new BusinessPartyDetectionService();
			var documentCreator = new MFilesDocumentCreator(config);

			foreach (var email in imap.FetchNewEmails(mailbox, encryption))
			{
				if (store.ProcessedMessageIds.Contains(email.MessageId))
					continue;

				foreach (var attachment in email.Attachments)
				{
					if (attachment.Content.Length > config.MaxAttachmentSizeBytes)
						continue;

					var idempotencyKey = $"{email.MessageId}:{attachment.FileHash}";
					if (store.ProcessedHashes.Contains(attachment.FileHash))
					{
						AddJob(store, mailbox.Id, email, attachment, "Duplicate", null, "Hash déjà traité", 0);
						continue;
					}

					var stopwatch = Stopwatch.StartNew();
					try
					{
						var documentType = classifier.Classify(email.Subject, email.BodyText, attachment.FileName);
						var party = partyDetector.Detect(email.FromAddress, email.Subject, email.BodyText, store);
						var partyName = party?.Name ?? string.Empty;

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

						store.ProcessedHashes.Add(attachment.FileHash);
						AddJob(store, mailbox.Id, email, attachment, "Completed", objectId, string.Empty, stopwatch.ElapsedMilliseconds, documentType, partyName);
					}
					catch (Exception ex)
					{
						AddJob(store, mailbox.Id, email, attachment, "Failed", null, ex.Message, stopwatch.ElapsedMilliseconds);
						SysUtils.ReportToEventLog(ex, "Email Capture Pro: échec traitement pièce jointe.");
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
			var store = new VaultDataRepository(vault).Load();
			foreach (var mailbox in store.Mailboxes.Where(m => m.IsActive))
			{
				try
				{
					SyncMailbox(vault, mailbox.Id);
				}
				catch (Exception ex)
				{
					SysUtils.ReportToEventLog(ex, $"Email Capture Pro: échec sync {mailbox.EmailAddress}");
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
