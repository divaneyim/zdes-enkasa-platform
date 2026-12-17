@echo off
chcp 65001 > nul
cd /d "%~dp0"
title Enkasa Şube Operasyon Paneli (Port 8082)
echo ========================================================
echo   T.C. ZIRAAT BANKASI - SUBE VE GISE OPERASYON TERMINALI
echo   Port: http://localhost:8082
echo ========================================================
echo.
echo Tarayici aciliyor...
start "" "http://localhost:8082"
call npx.cmd expo start --web --port 8082
echo.
pause
