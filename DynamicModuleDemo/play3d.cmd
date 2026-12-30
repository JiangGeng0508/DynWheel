@echo off
setlocal
cd /d "%~dp0"
set "out=Host\obj\ExploreBuild"
set "DYNWHEEL_DEMO_CONTENT=%CD%\Host\modules"
dotnet build Host -c Release --artifacts-path "%out%" || goto failed
dotnet "%out%\bin\Host\release\Host.dll" --play3d %*
if errorlevel 1 goto failed
exit /b 0
:failed
echo 3D game launch failed. Check the error above.
pause
exit /b 1
