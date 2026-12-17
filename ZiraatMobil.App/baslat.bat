@echo off
chcp 65001 > nul
cd /d "%~dp0"
title Enkasa Mobil - Musteri Bankaciligi (Port 8081)
echo ========================================================
echo   Enkasa Mobil (Musteri Bankaciligi) Baslatiliyor...
echo   Port: http://localhost:8081
echo ========================================================
echo.
echo Tarayici aciliyor...
start "" "http://localhost:8081"
call npx.cmd expo start --web --port 8081
echo.
pause
