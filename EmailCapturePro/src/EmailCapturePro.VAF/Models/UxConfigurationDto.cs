using System.Collections.Generic;
using System.Runtime.Serialization;

namespace EmailCapturePro.VAF.Models
{
	[DataContract]
	public class UxConfigurationDto
	{
		[DataMember(Name = "applicationEnabled")]
		public bool ApplicationEnabled { get; set; }

		[DataMember(Name = "version")]
		public string Version { get; set; } = "1.0.0";

		[DataMember(Name = "modules")]
		public Dictionary<string, bool> Modules { get; set; } = new Dictionary<string, bool>();

		[DataMember(Name = "enabledConnectors")]
		public List<string> EnabledConnectors { get; set; } = new List<string>();

		[DataMember(Name = "moduleLabels")]
		public Dictionary<string, string> ModuleLabels { get; set; } = new Dictionary<string, string>();
	}

	[DataContract]
	public class ModuleDescriptorDto
	{
		[DataMember(Name = "id")]
		public string Id { get; set; } = string.Empty;

		[DataMember(Name = "label")]
		public string Label { get; set; } = string.Empty;

		[DataMember(Name = "enabled")]
		public bool Enabled { get; set; }

		[DataMember(Name = "category")]
		public string Category { get; set; } = string.Empty;
	}
}
