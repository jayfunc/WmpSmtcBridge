# WMP SMTC 桥接

[English](README.md) | **简体中文**

给旧版 Windows Media Player（`wmplayer.exe`）补上系统媒体控件（SMTC）支持：在 Windows 媒体浮窗、锁屏、媒体键和蓝牙耳机控制里直接显示并控制 WMP 当前播放的内容。

## 下载

普通用户可以从 [Releases](https://github.com/jayfunc/WmpSmtcBridge/releases/latest) 下载最新的预构建 ZIP，解压后运行 `install.cmd`（英文）或 `install.zh-CN.cmd`（中文）。

## 为什么需要

旧版 Windows Media Player 至今仍是可用的本地播放器，但它不向 Windows 的 SMTC 发布会话，因此媒体键、系统媒体面板、蓝牙耳机控制都找不到它。它也不注册自动化对象到 ROT，无法从外部进程附着。这个项目以 **WMP 后台 UI 插件** 的形式运行在 `wmplayer.exe` 进程内，直接读取 `IWMPCore`，再把播放状态桥接到 SMTC。

## 功能

- 系统媒体面板显示标题、艺术家、专辑、封面和播放进度
- 播放 / 暂停 / 停止 / 上一首 / 下一首 / 拖动进度，全部转发回 WMP
- 媒体键、蓝牙耳机、锁屏控制按 Windows 当前媒体会话路由
- 切歌后自动刷新元数据和封面
- 同时支持 64 位和 32 位 WMP
- 插件随 WMP 启动加载、随 WMP 退出释放，没有额外常驻进程
- WMP 中没有当前媒体或退出时，自动清除 SMTC 会话

## 实现概要

- 注册为 WMP 的 `PLUGIN_TYPE_BACKGROUND` UI 插件，带 `PLUGIN_FLAGS_INSTALLAUTORUN`，由 WMP 自动加载（`IWMPPluginUI`）。
- 在 `wmplayer.exe` 进程内通过 `SetCore` 获得 `IWMPCore`，每 500 ms 轮询 `currentMedia`、`playState`、`currentPosition`。
- 用 `MediaPlayer.SystemMediaTransportControls` 在桌面进程中创建 SMTC 会话（绕过 `GetForCurrentView` 的 UWP 限制），应用身份就是 WMP 自身（`Microsoft.Windows.MediaPlayer64/32`）。
- 封面来自 Explorer 缩略图（Shell `IShellItemImageFactory`），可读取音频文件的内嵌封面。
- 安装器写入 HKLM 的 COM 注册与 `MediaPlayer\UIPlugins` 项，覆盖 64/32 位注册表视图。

## 系统要求

- Windows 10 / 11，已启用旧版 Windows Media Player（`wmplayer.exe`）
- .NET Framework 4.8（Windows 10/11 自带）
- 构建需要 .NET SDK 与 .NET Framework 4.8 Developer Pack（net48 目标）
- 安装/卸载需要管理员权限（写 HKLM）

## 构建

```bat
build.cmd
```

产物在 `dist\`：`WmpSmtcBridge.Setup.exe`、`WmpSmtcBridge.Plugin.dll`、`install.cmd`、`uninstall.cmd`、`install.zh-CN.cmd`、`uninstall.zh-CN.cmd`。

维护者：推送形如 `v1.0.0` 的 tag，GitHub Actions 会自动构建并发布 Release。

## 安装

1. 完全退出 Windows Media Player（含托盘/后台实例）。
2. 运行 `dist\install.cmd`（或 `dist\WmpSmtcBridge.Setup.exe install`），在 UAC 里确认。
3. 启动 WMP。首次安装会自动运行插件；如果系统媒体里仍未出现内容：
   - WMP 中按 `Ctrl+M` 打开菜单 → 工具 → 选项 → 插件，确认“WMP SMTC 桥接”存在并已启用；
   - 完全重启 WMP。

安装器默认英文（包括 WMP 插件显示名）。如需中文提示和中文插件名，运行 `dist\install.zh-CN.cmd`（或给安装器加 `--lang zh-CN`）；`status` 也支持同样的参数。

无需把 WMP 设为默认播放器，也不需要任何开机启动项。

## 使用

正常用 WMP 播放即可。系统音量面板/媒体浮窗、键盘媒体键、蓝牙耳机和锁屏控制会显示 WMP 的曲目并控制播放。媒体浮窗中的应用显示为 Windows Media Player。

## 状态与诊断

```bat
dist\WmpSmtcBridge.Setup.exe status
```

会显示 DLL、64/32 位 COM 注册、WMP 插件项、WMP 进程状态和最近日志。

- 日志：`%LOCALAPPDATA%\WmpSmtcBridge\bridge.log`
- 诊断工具：`tools\SmtcProbe`（需要 .NET 8 SDK 构建；读取/控制系统里所有 SMTC 会话）

```bat
dotnet run --project tools\SmtcProbe -- list
dotnet run --project tools\SmtcProbe -- toggle Microsoft.Windows.MediaPlayer64
dotnet run --project tools\SmtcProbe -- seek Microsoft.Windows.MediaPlayer64 60
dotnet run --project tools\SmtcProbe -- art Microsoft.Windows.MediaPlayer64 art.png
```

第二个参数按 `SourceAppUserModelId` 过滤；WMP 64 位为 `Microsoft.Windows.MediaPlayer64`，32 位为 `Microsoft.Windows.MediaPlayer32`。

## 卸载

先完全退出 WMP，然后运行 `dist\uninstall.cmd`（或 `dist\WmpSmtcBridge.Setup.exe uninstall`）。会删除 DLL、COM 注册和 WMP 插件项；日志保留。

## 已知限制

- 只针对旧版 WMP（`wmplayer.exe`）。Windows 11 的新版 Media Player 自带 SMTC，不需要本插件。
- 进度通过 500 ms 轮询同步，浮窗进度条可能有轻微延迟。
- 元数据依赖 WMP 对文件的标签解析；部分格式/网络流可能没有作者或专辑。
- 封面依赖 Explorer 缩略图；网络流、无内嵌封面的文件通常没有封面。
- 插件不等同于 WMP 的 UI 替换，不修改播放列表或播放行为；WMP 退出后桥接立即失效。
- 未签名 DLL 在部分企业策略下可能被拦截；需要时自行签名。

## 已验证

在 Windows 11（10.0.26300）+ WMP 12 上验证：

- 64 位与 32 位 WMP 均能自动加载插件
- SMTC 会话显示标题/艺术家/专辑/封面/时间轴
- GSMTC 发送 Play、Pause、Next、Previous、Seek 均正确转发到 WMP
- 切歌后元数据与封面刷新
- 关闭 WMP 后 SMTC 会话消失

## 维护要点

- mscoree 的 `CodeBase` 不能使用 `%20` 转义的路径（会报 `0x80070002`），安装器写入字面路径。
- COM 注册需要 `InprocServer32\<version>` 版本子键和 ProgID；只写根项会导致激活失败（已验证）。
- 插件 DLL 由 WMP 持有，升级或卸载前必须先退出 WMP。
- 若修改插件 CLSID，需要同步安装器里的 `PluginClsid` 常量。

## 许可

[MIT](LICENSE)
