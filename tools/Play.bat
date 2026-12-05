@echo off
setlocal EnableExtensions DisableDelayedExpansion
"%~dp0Runtime\dotnet.exe" "%~dp0TeamRpg.dll" %*
exit /b %errorlevel%
