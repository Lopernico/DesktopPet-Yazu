@echo off
REM Desktop Companion Launcher
REM Builds and runs the application

echo.
echo ==========================================
echo  Desktop Companion - Launcher
echo ==========================================
echo.

REM Check if .NET is installed
dotnet --version >nul 2>&1
if errorlevel 1 (
    echo ERROR: .NET SDK not found!
    echo Please install .NET 6.0 or later from:
    echo https://dotnet.microsoft.com/download
    pause
    exit /b 1
)

echo [1/3] Restoring dependencies...
cd /d "%~dp0"
dotnet restore

if errorlevel 1 (
    echo ERROR: Restore failed!
    pause
    exit /b 1
)

echo [2/3] Building project...
dotnet build

if errorlevel 1 (
    echo ERROR: Build failed!
    pause
    exit /b 1
)

echo [3/3] Launching Desktop Companion...
dotnet run

pause
