@echo off
setlocal
cd /d "%~dp0" || exit /b 1
where dotnet >nul 2>&1 || (echo Install .NET 10 SDK & pause & exit /b 1)
dotnet dev-certs https --check --trust >nul 2>&1
if errorlevel 1 dotnet dev-certs https --trust
if errorlevel 1 goto failed
dotnet build "Pr4-main\PR3_WPF.csproj" -c Debug
if errorlevel 1 goto failed
set "SEVER56_DESKTOP=1"
dotnet run --project "Api-main\PR3_API.csproj" --launch-profile https
if errorlevel 1 goto failed
exit /b 0
:failed
echo Sever 56 - startup failed. See the error above.
pause
exit /b 1
