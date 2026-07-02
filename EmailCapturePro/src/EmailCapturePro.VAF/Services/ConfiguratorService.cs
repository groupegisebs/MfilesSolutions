using System;
using System.Collections.Generic;
using System.Linq;
using EmailCapturePro.VAF.Modules;
using EmailCapturePro.VAF.Models;

namespace EmailCapturePro.VAF.Services
{
	public class ConfiguratorService
	{
		private static readonly Dictionary<string, string> Labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
		{
			[ModuleIds.Dashboard] = "Dashboard",
			[ModuleIds.ConfiguratorView] = "Vue configurateur",
			[ModuleIds.ConnectorImap] = "Connecteur IMAP",
			[ModuleIds.ConnectorMicrosoftGraph] = "Connecteur Microsoft 365",
			[ModuleIds.ConnectorGmail] = "Connecteur Gmail",
			[ModuleIds.Mailboxes] = "Gestion boîtes mail",
			[ModuleIds.ProcessingHistory] = "Historique de traitement",
			[ModuleIds.Classification] = "Classification automatique",
			[ModuleIds.BusinessPartyDetection] = "Détection fournisseur/client",
			[ModuleIds.CaptureRules] = "Règles de capture",
			[ModuleIds.MFilesMapping] = "Mapping M-Files",
			[ModuleIds.ManualSync] = "Sync manuelle",
			[ModuleIds.AutomaticSync] = "Sync automatique",
			[ModuleIds.DuplicateDetection] = "Détection doublons",
			[ModuleIds.WorkflowStart] = "Démarrage workflow"
		};

		public UxConfigurationDto Build(Configuration configuration)
		{
			var modules = configuration.Modules ?? new UxModuleConfiguration();
			var map = ToModuleMap(modules);

			return new UxConfigurationDto
			{
				ApplicationEnabled = configuration.Enabled,
				Version = "1.0.0",
				Modules = map,
				EnabledConnectors = GetEnabledConnectors(modules),
				ModuleLabels = Labels
			};
		}

		public IReadOnlyList<ModuleDescriptorDto> GetModuleDescriptors(Configuration configuration)
		{
			var modules = configuration.Modules ?? new UxModuleConfiguration();
			var map = ToModuleMap(modules);

			return map.Select(kv => new ModuleDescriptorDto
			{
				Id = kv.Key,
				Label = Labels.TryGetValue(kv.Key, out var label) ? label : kv.Key,
				Enabled = kv.Value,
				Category = GetCategory(kv.Key)
			}).OrderBy(d => d.Category).ThenBy(d => d.Label).ToList();
		}

		public bool IsModuleEnabled(Configuration configuration, string moduleId)
		{
			var dto = Build(configuration);
			return dto.Modules.TryGetValue(moduleId, out var enabled) && enabled;
		}

		public bool IsConnectorEnabled(Configuration configuration, string provider)
		{
			if (string.IsNullOrWhiteSpace(provider))
				return false;

			switch (provider.Trim().ToLowerInvariant())
			{
				case "imap":
				case "2":
					return IsModuleEnabled(configuration, ModuleIds.ConnectorImap);
				case "microsoftgraph":
				case "microsoft_graph":
				case "graph":
				case "0":
					return IsModuleEnabled(configuration, ModuleIds.ConnectorMicrosoftGraph);
				case "gmail":
				case "1":
					return IsModuleEnabled(configuration, ModuleIds.ConnectorGmail);
				default:
					return false;
			}
		}

		public string NormalizeProvider(string provider)
		{
			if (string.IsNullOrWhiteSpace(provider))
				return "Imap";

			switch (provider.Trim().ToLowerInvariant())
			{
				case "imap":
				case "2":
					return "Imap";
				case "microsoftgraph":
				case "microsoft_graph":
				case "graph":
				case "0":
					return "MicrosoftGraph";
				case "gmail":
				case "1":
					return "Gmail";
				default:
					return provider;
			}
		}

		private static Dictionary<string, bool> ToModuleMap(UxModuleConfiguration modules)
		{
			return new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
			{
				[ModuleIds.Dashboard] = modules.Dashboard,
				[ModuleIds.ConfiguratorView] = modules.ConfiguratorView,
				[ModuleIds.ConnectorImap] = modules.ConnectorImap,
				[ModuleIds.ConnectorMicrosoftGraph] = modules.ConnectorMicrosoftGraph,
				[ModuleIds.ConnectorGmail] = modules.ConnectorGmail,
				[ModuleIds.Mailboxes] = modules.Mailboxes,
				[ModuleIds.ProcessingHistory] = modules.ProcessingHistory,
				[ModuleIds.Classification] = modules.Classification,
				[ModuleIds.BusinessPartyDetection] = modules.BusinessPartyDetection,
				[ModuleIds.CaptureRules] = modules.CaptureRules,
				[ModuleIds.MFilesMapping] = modules.MFilesMapping,
				[ModuleIds.ManualSync] = modules.ManualSync,
				[ModuleIds.AutomaticSync] = modules.AutomaticSync,
				[ModuleIds.DuplicateDetection] = modules.DuplicateDetection,
				[ModuleIds.WorkflowStart] = modules.WorkflowStart
			};
		}

		private static List<string> GetEnabledConnectors(UxModuleConfiguration modules)
		{
			var connectors = new List<string>();
			if (modules.ConnectorImap) connectors.Add("Imap");
			if (modules.ConnectorMicrosoftGraph) connectors.Add("MicrosoftGraph");
			if (modules.ConnectorGmail) connectors.Add("Gmail");
			return connectors;
		}

		private static string GetCategory(string moduleId)
		{
			if (moduleId.StartsWith("connector_", StringComparison.OrdinalIgnoreCase))
				return "Connecteurs";
			if (moduleId.IndexOf("sync", StringComparison.OrdinalIgnoreCase) >= 0)
				return "Synchronisation";
			if (moduleId == ModuleIds.Classification
				|| moduleId == ModuleIds.BusinessPartyDetection
				|| moduleId == ModuleIds.CaptureRules
				|| moduleId == ModuleIds.DuplicateDetection)
				return "Traitement";
			if (moduleId == ModuleIds.MFilesMapping || moduleId == ModuleIds.WorkflowStart)
				return "M-Files";
			return "Interface";
		}
	}
}
