namespace WmpSmtcBridge.Setup.Localization
{
    internal static class EnglishStrings
    {
        public static SetupStrings Create()
        {
            return new SetupStrings
            {
                Title = "WMP SMTC Bridge Setup",
                UsageHeader = "Usage:",
                UsageInstall = "  WmpSmtcBridge.Setup.exe install [plugin.dll]   Install (default)",
                UsageUninstall = "  WmpSmtcBridge.Setup.exe uninstall              Uninstall",
                UsageStatus = "  WmpSmtcBridge.Setup.exe status                 Show status and recent log",
                UsageLanguage = "  --lang zh-CN                                   Use Chinese prompts and a Chinese WMP plug-in name",
                OperationFailed = "Operation failed: ",
                PluginNotFound = "WmpSmtcBridge.Plugin.dll was not found. Run build.cmd first, or pass the full path to the plug-in DLL.",
                PluginDll = "Plug-in DLL: ",
                InstalledAt = "Installed: ",
                RestartWmp = "Completely exit and restart Windows Media Player.",
                EnablePluginHintFormat = "If the media panel still shows no track, open the WMP menu (Ctrl+M) → Tools → Options → Plug-ins and make sure \"{0}\" is enabled.",
                LogPathLabel = "Log: ",
                UninstallHint = "Uninstall: WmpSmtcBridge.Setup.exe uninstall",
                Uninstalled = "WMP SMTC Bridge was uninstalled. The log is still at: ",
                PluginFileLabel = "Plug-in file: ",
                NotInstalled = "not installed",
                Com64 = "COM registration (64-bit): ",
                Com32 = "COM registration (32-bit): ",
                PluginEntry64 = "WMP plug-in entry (64-bit): ",
                PluginEntry32 = "WMP plug-in entry (32-bit): ",
                Missing = "missing",
                Present = "present",
                WmpProcess = "WMP process: ",
                Running = "running",
                NotRunning = "not running",
                RecentLog = "--- Recent log ---",
                WmpNotClosed = "Completely exit Windows Media Player before running this operation.",
                AdminRequiredInstall = "Administrator rights are required to install the WMP plug-in. Requesting UAC elevation...",
                AdminRequiredUninstall = "Administrator rights are required to uninstall the WMP plug-in. Requesting UAC elevation...",
                InstallDone = "Installation complete.",
                UninstallDone = "Uninstallation complete.",
                UacCancelled = "UAC elevation was cancelled.",
                ElevatedFailedFormat = "The elevated setup exited with code {0}.",
                PluginDisplayName = "WMP SMTC Bridge",
                PluginDescription = "Publishes Windows Media Player playback to the system media transport controls (SMTC)."
            };
        }
    }
}
