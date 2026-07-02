/* Email Capture Pro - ShellUI module (UIX V5) */

function OnNewShellUI(shellUI) {
	shellUI.Events.Register(
		Events.NewShellFrame,
		handleNewShellFrame
	);
}

function handleNewShellFrame(shellFrame) {
	shellFrame.Events.Register(
		Events.Started,
		function () {
			registerCommands(shellFrame);
		}
	);
}

function registerCommands(shellFrame) {
	try {
		shellFrame.Vault.VaultExtensionMethodOperations.ExecuteVaultExtensionMethod(
			"EmailCapturePro_GetUxConfiguration",
			"",
			function (result) {
				var config = {};
				try { config = JSON.parse(result); } catch (e) { return; }

				if (config.modules && config.modules.dashboard === false) {
					return;
				}

				addDashboardCommand(shellFrame);
			},
			function () {
				addDashboardCommand(shellFrame);
			}
		);
	} catch (e) {
		addDashboardCommand(shellFrame);
	}
}

function addDashboardCommand(shellFrame) {
	try {
		var commands = shellFrame.Commands;
		var cmd = commands.CreateCustomCommand("EmailCapturePro_OpenDashboard");
		cmd.Title = "Email Capture Pro";
		cmd.Icon = "dashboards/icon.svg";
		commands.AddCustomCommandToMenu(cmd, CommandLocation.MenuLocation_TopPaneMenu, 1);

		cmd.Events.Register(
			Events.Activated,
			function () {
				shellFrame.ShowDashboard("emailCaptureDashboard");
			}
		);
	} catch (e) {
		// Fallback silencieux si le menu n'est pas disponible sur cette plateforme.
	}
}
