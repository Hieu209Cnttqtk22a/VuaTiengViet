@echo off
REM ========================================
REM VuaTiengViet - Build and Run Script
REM ========================================

echo ========================================
echo VuaTiengViet - Game Tri Tue Tieng Viet
echo ========================================
echo.

REM Change to script directory
cd /d "%~dp0"

echo [1/3] Cleaning previous build...
dotnet clean VuaTiengViet.sln --configuration Release --nologo --verbosity quiet
if %ERRORLEVEL% NEQ 0 (
    echo ERROR: Clean failed!
    timeout /t 3 /nobreak >nul
    exit /b 1
)
echo       Done.
echo.

echo [2/3] Building project...
dotnet build VuaTiengViet.sln --configuration Release --nologo --verbosity minimal
if %ERRORLEVEL% NEQ 0 (
    echo ERROR: Build failed!
    timeout /t 3 /nobreak >nul
    exit /b 1
)
echo       Done.
echo.

echo [3/3] Running VuaTiengViet...
echo ========================================
echo.

REM Run the application
start "" "VuaTiengViet\bin\Release\net8.0-windows\VuaTiengViet.exe"

REM Wait a moment to ensure the app starts
timeout /t 2 /nobreak >nul

REM Check if the application is running
tasklist /FI "IMAGENAME eq VuaTiengViet.exe" 2>NUL | find /I /N "VuaTiengViet.exe">NUL
if %ERRORLEVEL% EQU 0 (
    echo Application started successfully!
    timeout /t 2 /nobreak >nul
) else (
    echo WARNING: Application may not have started correctly.
    timeout /t 3 /nobreak >nul
)

REM Auto-close the command window
exit
