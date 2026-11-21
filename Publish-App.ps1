<#
.SYNOPSIS
    Builds and publishes InvestPro Terminal (WPF .NET Framework 4.8.1) in Release mode,
    creates a portable ZIP package, and optionally compiles a Windows Setup.exe installer
    if Inno Setup (ISCC.exe) is installed.
#>

$ErrorActionPreference = "Stop"

$ProjectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$CsprojPath  = Join-Path $ProjectRoot "InvestmentApp.csproj"
$PublishRoot = Join-Path $ProjectRoot "publish"
$AppOutDir   = Join-Path $PublishRoot "InvestProTerminal"
$ZipPath     = Join-Path $PublishRoot "InvestProTerminal_v1.0.0_Portable.zip"
$IssPath     = Join-Path $ProjectRoot "Installer.iss"

Write-Host "============================================================" -ForegroundColor Cyan
Write-Host "  InvestPro Terminal - Release Publish & Packaging Script   " -ForegroundColor Cyan
Write-Host "============================================================" -ForegroundColor Cyan

# 1. Clean previous publish folder
if (Test-Path $PublishRoot) {
    Write-Host "[1/4] Cleaning previous publish directory..." -ForegroundColor Yellow
    Remove-Item -Recurse -Force $PublishRoot
}
New-Item -ItemType Directory -Path $AppOutDir -Force | Out-Null

# 2. Locate Visual Studio MSBuild (preferred for Windows Smart App Control trust)
$VsWhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$MSBuildPath = $null
if (Test-Path $VsWhere) {
    $MSBuildPath = & $VsWhere -latest -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
}

Write-Host "[2/4] Compiling Release build (.NET Framework 4.8.1)..." -ForegroundColor Yellow
if ($MSBuildPath -and (Test-Path $MSBuildPath)) {
    Write-Host "      Using Visual Studio MSBuild: $MSBuildPath" -ForegroundColor DarkGray
    & $MSBuildPath $CsprojPath /t:Rebuild /p:Configuration=Release /p:DebugType=none /p:DebugSymbols=false /v:minimal
} else {
    Write-Host "      Using dotnet build..." -ForegroundColor DarkGray
    dotnet build $CsprojPath -c Release
}

if ($LASTEXITCODE -ne 0) {
    throw "Release build failed with exit code $LASTEXITCODE."
}

# 3. Stage Release binaries into publish\InvestProTerminal
$ReleaseBinDir = Join-Path $ProjectRoot "bin\Release\net481"
if (-not (Test-Path (Join-Path $ReleaseBinDir "InvestmentApp.exe"))) {
    throw "Could not find compiled executable at $ReleaseBinDir\InvestmentApp.exe"
}

Write-Host "[3/4] Staging application binaries to: $AppOutDir" -ForegroundColor Yellow
Copy-Item -Path (Join-Path $ReleaseBinDir "InvestmentApp.exe") -Destination $AppOutDir -Force
if (Test-Path (Join-Path $ReleaseBinDir "InvestmentApp.exe.config")) {
    Copy-Item -Path (Join-Path $ReleaseBinDir "InvestmentApp.exe.config") -Destination $AppOutDir -Force
}

# Create Portable ZIP Archive
Compress-Archive -Path "$AppOutDir\*" -DestinationPath $ZipPath -Force
Write-Host "      Created Portable ZIP: $ZipPath" -ForegroundColor Green

# 4. Check for Inno Setup Compiler (ISCC.exe) to build Setup.exe installer automatically
$IsccCandidates = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles}\Inno Setup 6\ISCC.exe",
    "${env:LOCALAPPDATA}\Programs\Inno Setup 6\ISCC.exe"
)
$IsccPath = $IsccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1

if ($IsccPath -and (Test-Path $IssPath)) {
    Write-Host "[4/4] Inno Setup found! Building Windows Setup.exe installer..." -ForegroundColor Yellow
    & $IsccPath $IssPath
    Write-Host "      Setup Installer created in: $PublishRoot\InvestProTerminal_Setup.exe" -ForegroundColor Green
} else {
    Write-Host "[4/4] Optional: Install Inno Setup 6 (or use Visual Studio Installer Projects) to compile Installer.iss into InvestProTerminal_Setup.exe." -ForegroundColor Cyan
}

Write-Host ""
Write-Host "Publish Complete!" -ForegroundColor Green
Write-Host "  -> Standalone Executable : $AppOutDir\InvestmentApp.exe"
Write-Host "  -> Portable ZIP Package  : $ZipPath"
