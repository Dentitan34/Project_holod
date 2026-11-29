@echo off
setlocal
cd /d "%~dp0"
dotnet run --project "tests\Shop.Diagnostics\Shop.Diagnostics.csproj"
