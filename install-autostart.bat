@echo off
cd /d "%~dp0"
net session >nul 2>&1
if errorlevel 1 (
  echo Run this script as administrator.
  pause
  exit /b 1
)

echo Adding VictusDeck to Windows startup...
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference = 'Stop'; $app = Join-Path (Get-Location).Path 'VictusDeck.exe'; if (-not (Test-Path -LiteralPath $app -PathType Leaf)) { throw 'Build VictusDeck.exe before installing startup.' }; $dir = (Get-Location).Path; $userSid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value; $action = New-ScheduledTaskAction -Execute $app -WorkingDirectory $dir; $trigger = New-ScheduledTaskTrigger -AtLogOn; $trigger.Delay = 'PT5S'; $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Seconds 0); $principal = New-ScheduledTaskPrincipal -UserId $userSid -LogonType Interactive -RunLevel Highest; Register-ScheduledTask -TaskName 'VictusDeck' -Action $action -Trigger $trigger -Settings $settings -Principal $principal -Force | Out-Null"

if errorlevel 1 (
  echo Couldn't add the startup task.
  pause
  exit /b 1
)

echo.
rem Clean up startup entries from earlier builds.
schtasks /delete /tn "VictusControl" /f >nul 2>&1
schtasks /delete /tn "VictusKbd" /f >nul 2>&1
echo VictusDeck startup added.
echo - Starts 5 seconds after logon
echo - Runs on battery power
echo - Runs with administrator rights
pause
