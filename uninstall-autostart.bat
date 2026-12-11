@echo off
net session >nul 2>&1
if errorlevel 1 (
  echo Run this script as administrator.
  pause
  exit /b 1
)
schtasks /delete /tn "VictusDeck" /f >nul 2>&1
rem Clean up startup entries from earlier builds.
schtasks /delete /tn "VictusControl" /f >nul 2>&1
schtasks /delete /tn "VictusKbd" /f >nul 2>&1
echo VictusDeck startup removed.
pause
