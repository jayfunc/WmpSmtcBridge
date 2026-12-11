**Windows Media Player + System Media Transport Controls**

A ready-to-run package for legacy Windows Media Player (`wmplayer.exe`) on Windows 10/11.

### Install

1. Download the ZIP attached to this release and extract it to a folder.
2. Completely exit Windows Media Player.
3. Run `install.cmd` (English) or `install.zh-CN.cmd` (Chinese), then approve the UAC prompt.
4. Start Windows Media Player and play something. The track appears in the Windows media flyout and responds to media keys.

No extra background process is installed: the bridge is a WMP plug-in loaded by the player itself.

### Uninstall

Exit WMP, then run `uninstall.cmd` (or `uninstall.zh-CN.cmd`).

### Notes

- The package is not code-signed; Windows may show SmartScreen or UAC warnings.
- Log: `%LOCALAPPDATA%\WmpSmtcBridge\bridge.log`
- Documentation: `README.md` (English) and `README.zh-CN.md` (Chinese), included in the ZIP.
- SHA-256 checksum: `SHA256SUMS.txt`.
