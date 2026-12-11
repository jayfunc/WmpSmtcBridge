namespace WmpSmtcBridge.Setup.Localization
{
    internal static class ChineseStrings
    {
        public static SetupStrings Create()
        {
            return new SetupStrings
            {
                Title = "WMP SMTC 桥接安装器",
                UsageHeader = "用法:",
                UsageInstall = "  WmpSmtcBridge.Setup.exe install [plugin.dll]   安装（默认）",
                UsageUninstall = "  WmpSmtcBridge.Setup.exe uninstall              卸载",
                UsageStatus = "  WmpSmtcBridge.Setup.exe status                 查看状态与最近日志",
                UsageLanguage = "  --lang zh-CN                                   使用中文提示与中文 WMP 插件名",
                OperationFailed = "操作失败: ",
                PluginNotFound = "找不到 WmpSmtcBridge.Plugin.dll。请先运行 build.cmd，或传入插件 DLL 的完整路径。",
                PluginDll = "插件 DLL: ",
                InstalledAt = "安装完成: ",
                RestartWmp = "请完全退出并重新启动 Windows Media Player。",
                EnablePluginHintFormat = "如果系统媒体面板仍未出现曲目信息，请在 WMP 菜单（Ctrl+M）→ 工具 → 选项 → 插件 中确认“{0}”已启用。",
                LogPathLabel = "运行日志: ",
                UninstallHint = "卸载: WmpSmtcBridge.Setup.exe uninstall",
                Uninstalled = "已卸载 WMP SMTC 桥接。日志仍保留在: ",
                PluginFileLabel = "插件文件: ",
                NotInstalled = "未安装",
                Com64 = "COM 注册 (64 位): ",
                Com32 = "COM 注册 (32 位): ",
                PluginEntry64 = "WMP 插件项 (64 位): ",
                PluginEntry32 = "WMP 插件项 (32 位): ",
                Missing = "缺失",
                Present = "存在",
                WmpProcess = "WMP 进程: ",
                Running = "运行中",
                NotRunning = "未运行",
                RecentLog = "--- 最近日志 ---",
                WmpNotClosed = "请先完全退出 Windows Media Player 再执行此操作。",
                AdminRequiredInstall = "需要管理员权限来安装 WMP 插件，正在请求 UAC 授权...",
                AdminRequiredUninstall = "需要管理员权限来卸载 WMP 插件，正在请求 UAC 授权...",
                InstallDone = "安装完成。",
                UninstallDone = "卸载完成。",
                UacCancelled = "已取消 UAC 授权。",
                ElevatedFailedFormat = "提权后的安装器退出代码: {0}。",
                PluginDisplayName = "WMP SMTC 桥接",
                PluginDescription = "将 Windows Media Player 的播放信息与按键接入系统媒体控件（SMTC）。"
            };
        }
    }
}
