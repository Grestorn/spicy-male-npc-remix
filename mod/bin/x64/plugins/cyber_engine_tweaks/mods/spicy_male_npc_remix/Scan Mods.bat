@echo off
rem Double-click to search for body, skin and penis mods. Close the game first.
rem Run with -rescanGame to read the game's own archives again as well. Only needed after a game update.
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File "%~dp0body_finder\Scan Mods.ps1" %*
echo.
pause
