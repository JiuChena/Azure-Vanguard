@echo off
setlocal
cd /d "%~dp0"
dotnet run
set "exportCode=%ERRORLEVEL%"
pause
exit /b %exportCode%
