@echo off
setlocal
copy /Y "%~dp0src\Shop\baseline.json" "%~dp0src\Shop\work-data.json" >nul
if errorlevel 1 (
  echo Failed to restore work-data.json from baseline.json.
  exit /b 1
)
echo work-data.json restored from baseline.json.
