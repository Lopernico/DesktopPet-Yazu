#!/usr/bin/env pwsh
# Desktop Companion Launcher (PowerShell)

Write-Host "`n=========================================="  -ForegroundColor Cyan
Write-Host "  Desktop Companion - Launcher"            -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "`n"

# Check if .NET is installed
try {
    $dotnetVersion = dotnet --version
    Write-Host "✓ .NET SDK found: $dotnetVersion" -ForegroundColor Green
}
catch {
    Write-Host "✗ ERROR: .NET SDK not found!" -ForegroundColor Red
    Write-Host "  Please install .NET 6.0 or later from:"
    Write-Host "  https://dotnet.microsoft.com/download"
    Read-Host "Press Enter to exit"
    exit 1
}

# Get script directory
$scriptDir = Split-Path -Parent -Path $MyInvocation.MyCommand.Definition
Set-Location $scriptDir

# Step 1: Restore dependencies
Write-Host "[1/3] Restoring dependencies..." -ForegroundColor Yellow
dotnet restore

if ($LASTEXITCODE -ne 0) {
    Write-Host "✗ Restore failed!" -ForegroundColor Red
    Read-Host "Press Enter to exit"
    exit 1
}

# Step 2: Build project
Write-Host "`n[2/3] Building project..." -ForegroundColor Yellow
dotnet build

if ($LASTEXITCODE -ne 0) {
    Write-Host "✗ Build failed!" -ForegroundColor Red
    Read-Host "Press Enter to exit"
    exit 1
}

# Step 3: Run application
Write-Host "`n[3/3] Launching Desktop Companion..." -ForegroundColor Yellow
Write-Host "`nApplication is running. Close the window or press Ctrl+C to exit.`n" -ForegroundColor Green

dotnet run

Write-Host "`nLauncher closing..." -ForegroundColor Yellow
