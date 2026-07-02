using MFiles.VAF.Configuration;
using MFiles.VAF.Extensions.Dashboards;

namespace EmailCapturePro.VAF
{
	public class EmailCaptureDashboard : CustomDashboardUI
	{
		public EmailCaptureDashboard(VaultApplication vaultApplication, IConfigurationRequestContext context)
			: base(vaultApplication, context)
		{
		}

		public override string DashboardName => "Email Capture Pro";
	}
}
