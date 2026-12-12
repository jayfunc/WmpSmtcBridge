# WMP SMTC Bridge

**English** | [简体中文](README.zh-CN.md)

Adds System Media Transport Controls (SMTC) support to legacy Windows Media Player (`wmplayer.exe`): track metadata and playback controls now show up in the Windows media flyout, on the lock screen, and in hardware media keys and Bluetooth headset controls.

## Download

End users can download the latest prebuilt package from the [Releases page](https://github.com/jayfunc/WmpSmtcBridge/releases/latest). Extract the ZIP, then run `install.cmd` (English) or `install.zh-CN.cmd` (Chinese).

## Why this exists

Legacy Windows Media Player is still a capable local player, but it never publishes an SMTC session, so media keys, the Windows media panel, and Bluetooth headset controls cannot see it. It also does not register an automation object in the Running Object Table (ROT), so external processes cannot attach to it. This project runs as a **WMP background UI plug-in** inside the `wmplayer.exe` process, reads `IWMPCore` directly, and bridges the playback state to SMTC.

## Features

- Title, artist, album, artwork, and playback position in the Windows media flyout
- Play / pause / stop / next / previous / seek are forwarded to WMP
- Media keys, Bluetooth headsets, and lock-screen controls follow the active Windows media session
- Metadata and artwork refresh automatically when tracks change
- Works with both 64-bit and 32-bit WMP
- Loads with WMP and releases when WMP exits; no extra resident process
- Clears the SMTC session when WMP has no current media or exits

## How it works

- Registers as a WMP `PLUGIN_TYPE_BACKGROUND` UI plug-in with `PLUGIN_FLAGS_INSTALLAUTORUN`, so WMP loads it automatically (`IWMPPluginUI`).
- Receives `IWMPCore` through `SetCore` inside the `wmplayer.exe` process and polls `currentMedia`, `playState`, and `currentPosition` every 500 ms.
- Creates the SMTC session in a desktop process through `MediaPlayer.SystemMediaTransportControls`, bypassing the UWP-only `GetForCurrentView` restriction. The app identity is WMP itself (`Microsoft.Windows.MediaPlayer64/32`).
- Reads artwork from Explorer thumbnails (Shell `IShellItemImageFactory`), including embedded cover art.
- The installer writes HKLM COM registration and the `MediaPlayer\UIPlugins` entry for both 64-bit and 32-bit registry views.

## Requirements

- Windows 10 / 11 with legacy Windows Media Player (`wmplayer.exe`) enabled
- .NET Framework 4.8 (included in Windows 10/11)
- .NET SDK and the .NET Framework 4.8 Developer Pack to build (net48 target)
- Administrator rights to install or uninstall (writes HKLM)

## Build

```bat
build.cmd
```

Outputs to `dist\`: `WmpSmtcBridge.Setup.exe`, `WmpSmtcBridge.Plugin.dll`, `install.cmd`, `uninstall.cmd`, `install.zh-CN.cmd`, and `uninstall.zh-CN.cmd`.

Maintainers: pushing a tag such as `v1.0.0` triggers GitHub Actions to build and publish a GitHub Release.

## Install

1. Completely exit Windows Media Player (including any tray/background instance).
2. Run `dist\install.cmd` (or `dist\WmpSmtcBridge.Setup.exe install`) and confirm the UAC prompt.
3. Start WMP. The plug-in runs automatically on first install. If the media flyout still shows nothing:
   - In WMP, press `Ctrl+M` to open the menu, then go to Tools → Options → Plug-ins and make sure "WMP SMTC Bridge" is present and enabled.
   - Fully restart WMP.

The setup is English by default, including the WMP plug-in name. For Chinese prompts and the Chinese plug-in name, run `dist\install.zh-CN.cmd` (or pass `--lang zh-CN` to the setup). `status` accepts the same flag.

You do not need to make WMP the default player, and no startup entry is created.

## Usage

Just play media in WMP. The Windows media flyout/volume panel, keyboard media keys, Bluetooth headsets, and lock-screen controls show the current track and control playback. The media flyout lists the app as Windows Media Player.

## Status and diagnostics

```bat
dist\WmpSmtcBridge.Setup.exe status
```

Shows the DLL, 64/32-bit COM registration, WMP plug-in entries, WMP process state, and recent log lines.

- Log: `%LOCALAPPDATA%\WmpSmtcBridge\bridge.log`
- Diagnostic tool: `tools\SmtcProbe` (requires .NET 8 SDK to build; reads and controls every SMTC session on the system)

```bat
dotnet run --project tools\SmtcProbe -- list
dotnet run --project tools\SmtcProbe -- toggle Microsoft.Windows.MediaPlayer64
dotnet run --project tools\SmtcProbe -- seek Microsoft.Windows.MediaPlayer64 60
dotnet run --project tools\SmtcProbe -- art Microsoft.Windows.MediaPlayer64 art.png
```

The second argument filters by `SourceAppUserModelId`; 64-bit WMP is `Microsoft.Windows.MediaPlayer64`, 32-bit WMP is `Microsoft.Windows.MediaPlayer32`.

## Uninstall

Completely exit WMP, then run `dist\uninstall.cmd` (or `dist\WmpSmtcBridge.Setup.exe uninstall`). This removes the DLL, COM registration, and WMP plug-in entries; the log is kept.

## Known limitations

- Only targets legacy WMP (`wmplayer.exe`). The new Media Player in Windows 11 has native SMTC and does not need this plug-in.
- Position is synchronized by 500 ms polling, so the flyout progress bar may lag slightly.
- Metadata depends on WMP's tag parsing; some formats or network streams may lack an artist or album.
- Artwork depends on Explorer thumbnails; network streams and files without embedded cover art usually have no artwork.
- This is not a WMP UI replacement and does not modify playlists or playback behavior; the bridge stops working when WMP exits.
- An unsigned DLL may be blocked by some enterprise policies; sign it yourself if needed.

## Verified

Verified on Windows 11 (10.0.26300) with WMP 12:

- Both 64-bit and 32-bit WMP load the plug-in automatically
- The SMTC session shows title/artist/album/artwork/timeline
- GSMTC Play, Pause, Next, Previous, and Seek are all forwarded correctly to WMP
- Metadata and artwork refresh after a track change
- The SMTC session disappears when WMP exits

## Maintenance notes

- mscoree cannot resolve a percent-encoded `CodeBase` path (`%20`); it fails with `0x80070002`. The installer writes a literal path.
- COM registration needs the `InprocServer32\<version>` subkey and a ProgID; writing only the root entry fails activation (verified).
- The plug-in DLL is held by WMP; exit WMP before upgrading or uninstalling.
- If you change the plug-in CLSID, update the `PluginClsid` constant in the installer too.

## License

[MIT](LICENSE)
