@echo off
chcp 65001 >nul
title CyberHeist Baslatici

echo ============================================================
echo   CyberHeist — Veri Merkezi Sizma Oyunu Baslatiliyor...
echo ============================================================
echo.

cd /d "%~dp0"

if not exist "src\CyberHeist.Api\appsettings.Development.json" (
    echo [INFO] API icin appsettings.Development.json ornekten olusturuluyor...
    copy "src\CyberHeist.Api\appsettings.example.json" "src\CyberHeist.Api\appsettings.Development.json" >nul
)

echo [1/2] CyberHeist RESTful API baslatiliyor (http://localhost:5218/swagger)...
start "CyberHeist API (5218)" cmd /k "cd /d ""%~dp0"" && dotnet run --project src/CyberHeist.Api"

echo API ve SQLite veritabani hazirlaniyor, 4 saniye bekleniyor...
timeout /t 4 /nobreak >nul

echo [2/2] CyberHeist Blazor Web baslatiliyor (http://localhost:5018)...
start "CyberHeist Web (5018)" cmd /k "cd /d ""%~dp0"" && dotnet run --project src/CyberHeist.Web"

timeout /t 4 /nobreak >nul

echo.
echo ============================================================
echo   Uygulama Hazir!
echo   - Oyun Arayuzu (Web) : http://localhost:5018
echo   - REST API / Swagger : http://localhost:5218/swagger
echo ============================================================
echo.
start "" "http://localhost:5018"
start "" "http://localhost:5218/swagger"
pause
