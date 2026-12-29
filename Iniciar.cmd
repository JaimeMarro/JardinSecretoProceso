@echo off
setlocal
cd /d "%~dp0"
echo Miga Brava - http://localhost:5184
dotnet run --project src\MigaBrava
if errorlevel 1 pause
