using System.Runtime.Serialization;
using EmailCapturePro.VAF.Modules;
using MFiles.VAF.Configuration;
using MFiles.VAF.Extensions.Configuration;

namespace EmailCapturePro.VAF
{
	[DataContract]
	public class Configuration : ConfigurationBase
	{
		[DataMember]
		[JsonConfEditor(
			Label = "Activer la capture email",
			DefaultValue = true)]
		public bool Enabled { get; set; } = true;

		[DataMember]
		[JsonConfEditor(
			Label = "Intervalle de synchronisation (minutes)",
			DefaultValue = 5)]
		public int SyncIntervalMinutes { get; set; } = 5;

		[DataMember]
		[JsonConfEditor(
			Label = "Modules UX et fonctionnels",
			HelpText = "Active ou désactive les modules visibles et utilisables dans l'interface M-Files (UIX).")]
		public UxModuleConfiguration Modules { get; set; } = new UxModuleConfiguration();

		[DataMember]
		[JsonConfEditor(
			Label = "Alias classe document (M-Files)",
			DefaultValue = "CL.Document")]
		public string DocumentClassAlias { get; set; } = "CL.Document";

		[DataMember]
		[JsonConfEditor(
			Label = "Alias type d'objet document",
			DefaultValue = "OT.Document")]
		public string DocumentObjectTypeAlias { get; set; } = "OT.Document";

		[DataMember]
		[JsonConfEditor(
			Label = "Workflow alias (optionnel)",
			DefaultValue = "")]
		public string WorkflowAlias { get; set; } = string.Empty;

		[DataMember]
		[JsonConfEditor(
			Label = "État workflow initial (optionnel)",
			DefaultValue = "")]
		public string WorkflowStateAlias { get; set; } = string.Empty;

		[DataMember]
		[JsonConfEditor(
			Label = "Taille max pièce jointe (octets)",
			DefaultValue = 25000000)]
		public int MaxAttachmentSizeBytes { get; set; } = 25_000_000;

		[DataMember]
		[JsonConfEditor(
			Label = "Clé de chiffrement secrets IMAP",
			HelpText = "Utilisée pour chiffrer les mots de passe IMAP stockés dans le coffre.",
			DefaultValue = "change-me-in-mfiles-admin")]
		public string EncryptionKey { get; set; } = "change-me-in-mfiles-admin";

		[DataMember]
		[JsonConfEditor(
			Label = "URL API externe (optionnel)",
			HelpText = "Si renseignée, certaines opérations peuvent déléguer à l'API ASP.NET Core.",
			DefaultValue = "")]
		public string ExternalApiBaseUrl { get; set; } = string.Empty;
	}
}
