namespace EmailCapturePro.VAF.Modules
{
	/// <summary>
	/// Identifiants stables des modules — partagés entre VAF, vault extension methods et UIX.
	/// </summary>
	public static class ModuleIds
	{
		public const string Dashboard = "dashboard";
		public const string ConnectorImap = "connector_imap";
		public const string ConnectorMicrosoftGraph = "connector_microsoft_graph";
		public const string ConnectorGmail = "connector_gmail";
		public const string Mailboxes = "mailboxes";
		public const string ProcessingHistory = "processing_history";
		public const string Classification = "classification";
		public const string BusinessPartyDetection = "business_party_detection";
		public const string CaptureRules = "capture_rules";
		public const string MFilesMapping = "mfiles_mapping";
		public const string ManualSync = "manual_sync";
		public const string AutomaticSync = "automatic_sync";
		public const string DuplicateDetection = "duplicate_detection";
		public const string WorkflowStart = "workflow_start";
		public const string ConfiguratorView = "configurator_view";
	}
}
