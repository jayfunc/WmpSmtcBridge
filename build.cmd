@echo off
setlocal
cd /d "%~dp0"

dotnet build src\WmpSmtcBridge.Plugin\WmpSmtcBridge.Plugin.csproj -c Release || goto :error
dotnet build src\WmpSmtcBridge.Setup\WmpSmtcBridge.Setup.csproj -c Release || goto :error

if not exist dist mkdir dist
copy /y src\WmpSmtcBridge.Plugin\bin\Release\WmpSmtcBridge.Plugin.dll dist\ >nul || goto :error
copy /y src\WmpSmtcBridge.Setup\bin\Release\WmpSmtcBridge.Setup.exe dist\ >nul || goto :error
copy /y scripts\install.cmd dist\ >nul || goto :error
copy /y scripts\uninstall.cmd dist\ >nul || goto :error
copy /y scripts\install.zh-CN.cmd dist\ >nul || goto :error
copy /y scripts\uninstall.zh-CN.cmd dist\ >nul || goto :error

echo.
echo Built dist\
echo Install: dist\install.cmd (UAC required)
exit /b 0

:error
echo.
echo Build failed.
exit /b 1
