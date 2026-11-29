@echo off
rem Builds your latest changes and installs them as "Convert to Markdown (Test)",
rem next to the app from the Store (each has its own Start menu and right-click entry).
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0MakeStorePackage.ps1" -Test
if errorlevel 1 (
  echo.
  echo The test copy could not be made. Copy the red lines above and send them to Claude.
  pause
  exit /b 1
)
echo.
echo Installing the test copy...
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference = 'Stop'; Add-AppxPackage -Path '.\StoreBuild\ConvertToMarkdown_test.msix' -ForceUpdateFromAnyVersion -ForceApplicationShutdown"
if errorlevel 1 (
  echo Install failed. Copy the red lines above and send them to Claude.
  pause
  exit /b 1
)
echo.
echo Done. Start menu: "Convert to Markdown (Test)". Right-click a file for the same name in the menu.
echo To remove it: Settings ^> Apps ^> Convert to Markdown (Test) ^> Uninstall.
pause
