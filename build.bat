@echo off
cd /d "%~dp0"
setlocal
set "SOURCE=%~dp0VictusDeck.cs"
set "OUTPUT=%~dp0VictusDeck.exe"
set "MANIFEST=%~dp0app.manifest"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if not exist "%SOURCE%" (
  echo ERROR: Expected source file not found: "%SOURCE%"
  pause
  exit /b 1
)
if not exist "%MANIFEST%" (
  echo ERROR: Application manifest not found: "%MANIFEST%"
  pause
  exit /b 1
)
if not exist "%CSC%" (
  set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
)
if not exist "%CSC%" (
  echo ERROR: .NET Framework C# compiler was not found.
  pause
  exit /b 1
)

echo Stopping running instances...
taskkill /f /im VictusDeck.exe >nul 2>&1
timeout /t 1 /nobreak >nul

echo Compiling: "%SOURCE%"
"%CSC%" /nologo /target:winexe /out:"%OUTPUT%" /win32manifest:"%MANIFEST%" /r:System.dll /r:System.Core.dll /r:System.Management.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll "%SOURCE%"
if errorlevel 1 (
  echo.
  echo Compilation ERROR!
  pause
  exit /b 1
)

echo.
echo Success: "%OUTPUT%" compiled successfully.
if /I "%~1"=="/buildonly" exit /b 0
echo Starting application...
start "" "%OUTPUT%"
pause
