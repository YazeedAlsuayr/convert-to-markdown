@echo off
rem Makes the file to upload to Microsoft Partner Center: Output\ConvertToMarkdown_x.x.0.0_x64.msix
rem It asks for the version number and suggests the next one. The identity comes from StoreIdentity.txt.
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0MakeStorePackage.ps1"
if errorlevel 1 (
  echo.
  echo The Store package could not be made. Copy the red lines above and send them to Claude.
  pause
  exit /b 1
)
start "" "%~dp0Output"
pause
