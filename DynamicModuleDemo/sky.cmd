@echo off
setlocal
cd /d "%~dp0"
set "out=Host\obj\SkyBuild"
dotnet build DynamicModuleDemo.slnx -c Release --artifacts-path "%out%" || goto failed
dotnet "%out%\bin\Host\release\Host.dll" --sky %*
if errorlevel 1 goto failed
exit /b 0
:failed
echo Sky voyage launch failed. Check the error above.
pause
exit /b 1
