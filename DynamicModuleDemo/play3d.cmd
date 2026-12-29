@echo off
setlocal
cd /d "%~dp0"
dotnet build DynamicModuleDemo.slnx --configuration Release || goto failed
for %%M in (PlayerControllerModule ShrineSceneModule DunesSceneModule AuroraSceneModule CitySceneModule RegionModule) do (
    copy /Y "Modules\%%M\bin\Release\net11.0\%%M.dll" "Host\modules\" >nul || goto failed
)
dotnet run --project Host --configuration Release --no-build -- --play3d %*
if errorlevel 1 goto failed
exit /b 0
:failed
echo 3D game launch failed. Check the error above.
pause
exit /b 1
