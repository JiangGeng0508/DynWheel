@echo off
setlocal
cd /d "%~dp0"
dotnet build DynamicModuleDemo.slnx || goto failed
for %%M in (EnemyModule UiModule) do (
    copy /Y "Modules\%%M\bin\Debug\net11.0\%%M.dll" "Host\modules\" >nul || goto failed
)
dotnet run --project Host -- --play
if errorlevel 1 goto failed
exit /b 0
:failed
echo Game launch failed. Check the error above.
pause
exit /b 1
