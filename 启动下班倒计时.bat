@echo off
chcp 65001 >nul
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -STA -File "%~dp0offwork-countdown.ps1"
if errorlevel 1 (
  echo.
  echo 启动失败，请把上方错误信息发给豆包。
  pause
)
