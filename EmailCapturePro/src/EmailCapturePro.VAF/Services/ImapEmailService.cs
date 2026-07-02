using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using EmailCapturePro.VAF.Models;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using MimeKit;

namespace EmailCapturePro.VAF.Services
{
	public class ImapEmailService
	{
		public ConnectionTestResult TestConnection(MailboxModel mailbox, SecretEncryption encryption)
		{
			try
			{
				using (var client = Connect(mailbox, encryption))
				{
					client.Inbox.Open(FolderAccess.ReadOnly);
					var unread = client.Inbox.Search(SearchQuery.NotSeen);
					client.Disconnect(true);
					return new ConnectionTestResult(true, "Connexion IMAP réussie.", unread.Count);
				}
			}
			catch (Exception ex)
			{
				return new ConnectionTestResult(false, ex.Message, 0);
			}
		}

		public IList<EmailBatchItem> FetchNewEmails(MailboxModel mailbox, SecretEncryption encryption)
		{
			var results = new List<EmailBatchItem>();

			using (var client = Connect(mailbox, encryption))
			{
				client.Inbox.Open(FolderAccess.ReadOnly);
				var query = SearchQuery.NotSeen;
				if (mailbox.LastSyncDate.HasValue)
					query = query.And(SearchQuery.DeliveredAfter(mailbox.LastSyncDate.Value.AddMinutes(-1)));

				foreach (var uid in client.Inbox.Search(query).Take(50))
				{
					try
					{
						var message = client.Inbox.GetMessage(uid);
						var attachments = ExtractPdfAttachments(message);
						if (attachments.Count == 0)
							continue;

						results.Add(new EmailBatchItem
						{
							MessageId = uid.ToString(),
							Subject = message.Subject ?? string.Empty,
							FromAddress = message.From.Mailboxes.FirstOrDefault()?.Address ?? string.Empty,
							BodyText = message.TextBody ?? string.Empty,
							ReceivedAt = message.Date.UtcDateTime,
							Attachments = attachments
						});
					}
					catch
					{
						// Ignorer les messages problématiques.
					}
				}

				client.Disconnect(true);
			}

			return results;
		}

		public void MarkAsProcessed(MailboxModel mailbox, SecretEncryption encryption, string messageId)
		{
			if (!UniqueId.TryParse(messageId, out var uid))
				return;

			using (var client = Connect(mailbox, encryption))
			{
				client.Inbox.Open(FolderAccess.ReadWrite);
				client.Inbox.AddFlags(uid, MessageFlags.Seen, true);
				client.Disconnect(true);
			}
		}

		private static ImapClient Connect(MailboxModel mailbox, SecretEncryption encryption)
		{
			var client = new ImapClient();
			var port = mailbox.ImapPort > 0 ? mailbox.ImapPort : (mailbox.UseSsl ? 993 : 143);
			client.Connect(mailbox.ImapHost, port, mailbox.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable);
			var password = encryption.Decrypt(mailbox.ImapPasswordEncrypted);
			client.Authenticate(mailbox.ImapUsername, password);
			return client;
		}

		private static List<EmailAttachmentItem> ExtractPdfAttachments(MimeMessage message)
		{
			var attachments = new List<EmailAttachmentItem>();
			foreach (var part in message.Attachments.OfType<MimePart>())
			{
				using (var ms = new MemoryStream())
				{
					part.Content.DecodeTo(ms);
					var content = ms.ToArray();
					if (content.Length == 0)
						continue;

					var fileName = part.FileName ?? "attachment.bin";
					if (!fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
						continue;

					attachments.Add(new EmailAttachmentItem
					{
						FileName = fileName,
						ContentType = part.ContentType.MimeType,
						Content = content,
						FileHash = ComputeSha256(content)
					});
				}
			}

			return attachments;
		}

		public static string ComputeSha256(byte[] content)
		{
			using (var sha = SHA256.Create())
			{
				return BitConverter.ToString(sha.ComputeHash(content)).Replace("-", string.Empty).ToLowerInvariant();
			}
		}
	}

	public class ConnectionTestResult
	{
		public ConnectionTestResult(bool success, string message, int unreadCount)
		{
			Success = success;
			Message = message;
			UnreadCount = unreadCount;
		}

		public bool Success { get; }
		public string Message { get; }
		public int UnreadCount { get; }
	}

	public class EmailBatchItem
	{
		public string MessageId { get; set; } = string.Empty;
		public string Subject { get; set; } = string.Empty;
		public string FromAddress { get; set; } = string.Empty;
		public string BodyText { get; set; } = string.Empty;
		public DateTime ReceivedAt { get; set; }
		public List<EmailAttachmentItem> Attachments { get; set; } = new List<EmailAttachmentItem>();
	}

	public class EmailAttachmentItem
	{
		public string FileName { get; set; } = string.Empty;
		public string ContentType { get; set; } = string.Empty;
		public byte[] Content { get; set; } = Array.Empty<byte>();
		public string FileHash { get; set; } = string.Empty;
	}
}
