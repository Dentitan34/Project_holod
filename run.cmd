@echo off
setlocal
cd /d "%~dp0"
dotnet run --project "src\Shop\Shop.csproj" -- "%~dp0src\Shop\work-data.json"
