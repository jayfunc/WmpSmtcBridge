using System;

namespace WmpSmtcBridge.Setup.Localization
{
    internal sealed class SetupStrings
    {
        public string Title;
        public string UsageHeader;
        public string UsageInstall;
        public string UsageUninstall;
        public string UsageStatus;
        public string UsageLanguage;
        public string OperationFailed;
        public string PluginNotFound;
        public string PluginDll;
        public string InstalledAt;
        public string RestartWmp;
        public string EnablePluginHintFormat;
        public string LogPathLabel;
        public string UninstallHint;
        public string Uninstalled;
        public string PluginFileLabel;
        public string NotInstalled;
        public string Com64;
        public string Com32;
        public string PluginEntry64;
        public string PluginEntry32;
        public string Missing;
        public string Present;
        public string WmpProcess;
        public string Running;
        public string NotRunning;
        public string RecentLog;
        public string WmpNotClosed;
        public string AdminRequiredInstall;
        public string AdminRequiredUninstall;
        public string InstallDone;
        public string UninstallDone;
        public string UacCancelled;
        public string ElevatedFailedFormat;
        public string PluginDisplayName;
        public string PluginDescription;
    }

    internal static class SetupLocalization
    {
        private static readonly SetupStrings English = EnglishStrings.Create();
        private static readonly SetupStrings Chinese = ChineseStrings.Create();

        public static SetupStrings Current { get; private set; } = English;

        public static string Language { get; private set; } = "en";

        public static void Select(string language)
        {
            if (string.Equals(language, "zh-CN", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(language, "zh", StringComparison.OrdinalIgnoreCase))
            {
                Current = Chinese;
                Language = "zh-CN";
                return;
            }

            Current = English;
            Language = "en";
        }
    }
}
