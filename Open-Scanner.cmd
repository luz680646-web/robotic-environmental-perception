@echo off
setlocal
set "RADAR_PORT=%~1"
if not defined RADAR_PORT set "RADAR_PORT=COM3"
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -STA -ExecutionPolicy Bypass -File "%~dp0Run-Radar.ps1" -Port "%RADAR_PORT%"
if errorlevel 1 pause
