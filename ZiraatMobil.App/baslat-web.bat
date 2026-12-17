@echo off
cd /d "%~dp0"
title Enkasa Mobil - Musteri Bankaciligi (Web)
echo ========================================================
echo   Enkasa Mobil (Web Modu) Baslatiliyor...
echo   Port: 8081 (Web)
echo ========================================================
echo.
call npx.cmd expo start --web --port 8081
echo.
pause
