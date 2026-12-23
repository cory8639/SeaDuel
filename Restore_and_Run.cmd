@echo off
cd /d "%~dp0"
dotnet restore Game\Pearl.csproj --source "%CD%\Offline" --source https://api.nuget.org/v3/index.json --ignore-failed-sources -p:NuGetAudit=false
if errorlevel 1 goto fail
dotnet run --no-restore --project Game\Pearl.csproj
if not errorlevel 1 exit /b 0
:fail
pause
