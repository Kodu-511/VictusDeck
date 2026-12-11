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
  echo ERROR: Expected source file not found: "%SOURCE%"
  if not defined BUILDONLY pause
  exit /b 1
)
if not exist "%MANIFEST%" (
  echo ERROR: Application manifest not found: "%MANIFEST%"
  if not defined BUILDONLY pause
  exit /b 1
)
if not exist "%CSC%" (
  set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)
if not exist "%CSC%" (
  echo ERROR: .NET Framework C# compiler was not found.
  if not defined BUILDONLY pause
  exit /b 1
)

echo Compiling: "%SOURCE%"
"%CSC%" /nologo /target:winexe /out:"%OUTPUT%" /win32manifest:"%MANIFEST%" /r:System.dll /r:System.Core.dll /r:System.Management.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll "%SOURCE%"
if errorlevel 1 (
  echo.
  echo Compilation ERROR!
  echo If VictusDeck is running, disable Eco and exit it from the tray before rebuilding.
  if not defined BUILDONLY pause
  exit /b 1
)

echo.
echo Success: "%OUTPUT%" compiled successfully.
if defined BUILDONLY exit /b 0
echo Starting application...
start "" "%OUTPUT%"
pause
