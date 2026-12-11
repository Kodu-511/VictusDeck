@echo off
cd /d "%~dp0"
setlocal
set "BUILDONLY="
if /I "%~1"=="/buildonly" set "BUILDONLY=1"
set "SOURCE=%~dp0VictusDeck.cs"
set "OUTPUT=%~dp0VictusDeck.exe"
set "MANIFEST=%~dp0app.manifest"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if not exist "%SOURCE%" (
  echo ERROR: Missing source: "%SOURCE%"
  if not defined BUILDONLY pause
  exit /b 1
)
if not exist "%MANIFEST%" (
  echo ERROR: Missing manifest: "%MANIFEST%"
  if not defined BUILDONLY pause
  exit /b 1
)
if not exist "%CSC%" (
  set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)
if not exist "%CSC%" (
  echo ERROR: .NET Framework compiler not found.
  if not defined BUILDONLY pause
  exit /b 1
)

echo Compiling: "%SOURCE%"
"%CSC%" /nologo /target:winexe /out:"%OUTPUT%" /win32manifest:"%MANIFEST%" /r:System.dll /r:System.Core.dll /r:System.Management.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll "%SOURCE%"
if errorlevel 1 (
  echo.
  echo Build failed.
  echo Disable Eco and exit VictusDeck from the tray before rebuilding.
  if not defined BUILDONLY pause
  exit /b 1
)

echo.
echo Built: "%OUTPUT%"
if defined BUILDONLY exit /b 0
echo Starting VictusDeck...
start "" "%OUTPUT%"
pause
