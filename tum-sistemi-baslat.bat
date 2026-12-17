@echo off
chcp 65001 > nul
title ZDES Web Magazasi & Enkasa Masaustu Bankacilik - Tum Sistemi Baslatici
echo ==============================================================================
echo   ZDES E-TICARET & ENKASA BANKACILIK - TAM SISTEM ORKESTRASYON
echo ==============================================================================
echo [1/3] ZDES Web Magazasi ve Enkasa Pay API Baslatiliyor (Port 5000)...
start "ZDES Web Magazasi & Enkasa Pay API (Port 5000)" cmd /k "cd /d "%~dp0ZDES.Web" && baslat-web.bat"

timeout /t 3 /nobreak > nul

echo [2/3] Enkasa ATM Kiosk Terminali (Masaustu C# WinForms) Baslatiliyor...
start "Enkasa ATM Kiosk" cmd /c "dotnet run --project "%~dp0ZDES.Banka.Musteri\ZDES.Banka.Musteri.csproj""

timeout /t 2 /nobreak > nul

echo [3/3] Enkasa Sube & Personel Portali (Masaustu C# WinForms) Baslatiliyor...
start "Enkasa Sube Portali" cmd /c "dotnet run --project "%~dp0ZDES.Banka.Personel\ZDES.Banka.Personel.csproj""

echo ==============================================================================
echo Tum bilesenler baslatildi:
echo   - ZDES Resmi Online Teknoloji Magazasi (Web) : http://localhost:5000
echo   - Enkasa ATM Kiosk Terminali (Masaustu)      : ZDES.Banka.Musteri.exe
echo   - Enkasa Sube & Personel Portali (Masaustu)  : ZDES.Banka.Personel.exe
echo.
echo Not: Mobil uygulamalar (Expo / React Native) icin ZiraatMobil.App veya
echo      ZiraatMobil.Personel klasorunde "npx expo start" calistirabilirsiniz.
echo ==============================================================================
pause
