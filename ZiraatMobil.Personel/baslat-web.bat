@echo off
cd /d "%~dp0"
title Enkasa Şube Operasyon Paneli (Web)
echo ========================================================
echo   T.C. ZIRAAT BANKASI - SUBE VE GISE OPERASYON TERMINALI
echo   Port: 8082 (Web)
echo ========================================================
echo.
call npx.cmd expo start --web --port 8082
echo.
pause
