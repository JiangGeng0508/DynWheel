@echo off
setlocal
cd /d "%~dp0"
set "out=Host\obj\BattleBuild"
set "DYNWHEEL_DEMO_CONTENT=%CD%\Host\modules"
dotnet build Host --artifacts-path "%out%" || goto failed
dotnet "%out%\bin\Host\debug\Host.dll" --play
if errorlevel 1 goto failed
exit /b 0
:failed
echo Game launch failed. Check the error above.
pause
exit /b 1
