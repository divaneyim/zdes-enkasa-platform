@echo off
chcp 65001 > nul
title ZDES — Resmi Online Teknoloji Magazasi & Enkasa Pay API (Port 5000)
set ASPNETCORE_ENVIRONMENT=Development
echo ==============================================================================
echo   ZDES Resmi Online Teknoloji Magazasi & Enkasa Pay 3D Secure API
echo   Adres: http://localhost:5000
echo ==============================================================================
cd /d "%~dp0"
echo Tarayici aciliyor (ZDES Web Magazasi)...
start "" "http://localhost:5000"
dotnet run --urls "http://localhost:5000"
pause
