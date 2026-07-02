using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace EmailCapturePro.VAF.Models
{
	[DataContract]
	public class MailboxModel
	{
		[DataMember] public Guid Id { get; set; } = Guid.NewGuid();
		[DataMember] public string EmailAddress { get; set; } = string.Empty;
		[DataMember] public string DisplayName { get; set; } = string.Empty;
		[DataMember] public bool IsActive { get; set; } = true;
		[DataMember] public int PollingIntervalMinutes { get; set; } = 5;
		[DataMember] public DateTime? LastSyncDate { get; set; }
		[DataMember] public string ImapHost { get; set; } = string.Empty;
		[DataMember] public int ImapPort { get; set; } = 993;
		[DataMember] public string ImapUsername { get; set; } = string.Empty;
		[DataMember] public string ImapPasswordEncrypted { get; set; } = string.Empty;
		[DataMember] public bool UseSsl { get; set; } = true;
		[DataMember] public string ProcessedFolderName { get; set; } = "EmailCapturePro/Processed";
		[DataMember] public string Provider { get; set; } = "Imap";
	}

	[DataContract]
	public class ProcessingJobModel
	{
		[DataMember] public Guid Id { get; set; } = Guid.NewGuid();
		[DataMember] public Guid MailboxId { get; set; }
		[DataMember] public string Status { get; set; } = "Pending";
		[DataMember] public string EmailSubject { get; set; } = string.Empty;
		[DataMember] public string AttachmentFileName { get; set; } = string.Empty;
		[DataMember] public string FileHash { get; set; } = string.Empty;
		[DataMember] public int? MFilesObjectId { get; set; }
		[DataMember] public string DocumentType { get; set; } = "Unknown";
		[DataMember] public string BusinessParty { get; set; } = string.Empty;
		[DataMember] public string ErrorMessage { get; set; } = string.Empty;
		[DataMember] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
		[DataMember] public long? DurationMs { get; set; }
	}

	[DataContract]
	public class BusinessPartyModel
	{
		[DataMember] public string Name { get; set; } = string.Empty;
		[DataMember] public string Type { get; set; } = "Supplier";
		[DataMember] public string EmailDomains { get; set; } = string.Empty;
		[DataMember] public string Keywords { get; set; } = string.Empty;
	}

	[DataContract]
	public class VaultDataStore
	{
		[DataMember] public List<MailboxModel> Mailboxes { get; set; } = new List<MailboxModel>();
		[DataMember] public List<ProcessingJobModel> ProcessingJobs { get; set; } = new List<ProcessingJobModel>();
		[DataMember] public List<BusinessPartyModel> BusinessParties { get; set; } = new List<BusinessPartyModel>();
		[DataMember] public HashSet<string> ProcessedHashes { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		[DataMember] public HashSet<string> ProcessedMessageIds { get; set; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
	}
}
