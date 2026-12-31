@echo off
rem Builds dist\scc_quiet.exe with the C# compiler that comes with Windows.
cd /d "%~dp0..\.."
if not exist dist mkdir dist
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize /platform:x64 /target:exe /out:dist\scc_quiet.exe tools\scc_quiet\scc_quiet.cs
