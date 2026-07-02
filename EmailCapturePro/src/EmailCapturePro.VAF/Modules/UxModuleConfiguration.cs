using System.Runtime.Serialization;
using MFiles.VAF.Configuration;

namespace EmailCapturePro.VAF.Modules
{
	/// <summary>
	/// Configurateur des modules UX et fonctionnels.
	/// Éditable dans M-Files Admin → Other Applications → Email Capture Pro → Configuration.
	/// </summary>
	[DataContract]
	public class UxModuleConfiguration
	{
		[DataMember]
		[JsonConfEditor(Label = "Dashboard — statistiques", DefaultValue = true)]
		public bool Dashboard { get; set; } = true;

		[DataMember]
		[JsonConfEditor(Label = "Vue configurateur (modules actifs)", DefaultValue = true)]
		public bool ConfiguratorView { get; set; } = true;

		[DataMember]
		[JsonConfEditor(Label = "Connecteur IMAP", DefaultValue = true)]
		public bool ConnectorImap { get; set; } = true;

		[DataMember]
		[JsonConfEditor(Label = "Connecteur Microsoft 365 / Graph", DefaultValue = false)]
		public bool ConnectorMicrosoftGraph { get; set; } = false;

		[DataMember]
		[JsonConfEditor(Label = "Connecteur Gmail", DefaultValue = false)]
		public bool ConnectorGmail { get; set; } = false;

		[DataMember]
		[JsonConfEditor(Label = "Gestion des boîtes mail", DefaultValue = true)]
		public bool Mailboxes { get; set; } = true;

		[DataMember]
		[JsonConfEditor(Label = "Historique de traitement", DefaultValue = true)]
		public bool ProcessingHistory { get; set; } = true;

		[DataMember]
		[JsonConfEditor(Label = "Classification automatique", DefaultValue = true)]
		public bool Classification { get; set; } = true;

		[DataMember]
		[JsonConfEditor(Label = "Détection fournisseur / client", DefaultValue = true)]
		public bool BusinessPartyDetection { get; set; } = true;

		[DataMember]
		[JsonConfEditor(Label = "Règles de capture (future)", DefaultValue = false)]
		public bool CaptureRules { get; set; } = false;

		[DataMember]
		[JsonConfEditor(Label = "Mapping M-Files (future)", DefaultValue = false)]
		public bool MFilesMapping { get; set; } = false;

		[DataMember]
		[JsonConfEditor(Label = "Synchronisation manuelle", DefaultValue = true)]
		public bool ManualSync { get; set; } = true;

		[DataMember]
		[JsonConfEditor(Label = "Synchronisation automatique (tâche planifiée)", DefaultValue = true)]
		public bool AutomaticSync { get; set; } = true;

		[DataMember]
		[JsonConfEditor(Label = "Détection des doublons (hash)", DefaultValue = true)]
		public bool DuplicateDetection { get; set; } = true;

		[DataMember]
		[JsonConfEditor(Label = "Démarrage workflow M-Files", DefaultValue = true)]
		public bool WorkflowStart { get; set; } = true;
	}
}
