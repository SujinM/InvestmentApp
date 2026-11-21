@echo off
title InvestPro Terminal - Release Publisher
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Publish-App.ps1"
if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [ERROR] Publish failed. Make sure InvestmentApp is not currently running in Visual Studio.
    pause
    exit /b %ERRORLEVEL%
)
echo.
pause
