<#
.SYNOPSIS
    Builds, Digitally Signs (SHA-256 Authenticode), and Packages InvestPro Terminal v1.0.0
    into a standalone Windows Setup Wizard (InvestProTerminal_Setup_v1.0.0.exe) ready for another PC.
#>

$ErrorActionPreference = "Stop"

$AppVersion  = "1.0.0.0"
$ShortVer    = "1.0.0"
$Publisher   = "InvestPro Financial Systems"
$ProductName = "InvestPro Portfolio Terminal"

$ProjectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$CsprojPath  = Join-Path $ProjectRoot "InvestmentApp.csproj"
$PublishRoot = Join-Path $ProjectRoot "publish"
$AppOutDir   = Join-Path $PublishRoot "InvestProTerminal"
$CertDir     = Join-Path $PublishRoot "Certificates"
$DistDir     = Join-Path $PublishRoot "Transfer_To_Another_PC"
$SetupExeOut = Join-Path $DistDir "InvestProTerminal_Setup_v$ShortVer.exe"
$PortableZip = Join-Path $PublishRoot "InvestProTerminal_v$ShortVer`_Portable.zip"
$FullBundleZip = Join-Path $PublishRoot "InvestProTerminal_v$ShortVer`_Installer_Bundle.zip"

Write-Host "====================================================================" -ForegroundColor Cyan
Write-Host "  InvestPro Terminal v$ShortVer - Release, Code Signing & Setup Builder" -ForegroundColor Cyan
Write-Host "====================================================================" -ForegroundColor Cyan

# 1. Prepare Publish Directories
if (Test-Path $PublishRoot) {
    Write-Host "[1/5] Cleaning previous publish folder..." -ForegroundColor Yellow
    Remove-Item -Recurse -Force $PublishRoot
}
New-Item -ItemType Directory -Path $AppOutDir -Force | Out-Null
New-Item -ItemType Directory -Path $CertDir -Force | Out-Null
New-Item -ItemType Directory -Path $DistDir -Force | Out-Null

# 2. Build Release Configuration (.NET Framework 4.8.1)
$VsWhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$MSBuildPath = $null
if (Test-Path $VsWhere) {
    $MSBuildPath = & $VsWhere -latest -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
}

Write-Host "[2/5] Compiling Release executable with Version ($AppVersion) & Publisher metadata..." -ForegroundColor Yellow
if ($MSBuildPath -and (Test-Path $MSBuildPath)) {
    & $MSBuildPath $CsprojPath /t:Rebuild /p:Configuration=Release /p:DebugType=none /p:DebugSymbols=false /v:minimal
} else {
    dotnet build $CsprojPath -c Release
}

if ($LASTEXITCODE -ne 0) {
    throw "Release build failed with exit code $LASTEXITCODE."
}

$ReleaseBinDir = Join-Path $ProjectRoot "bin\Release\net481"
$CompiledExe   = Join-Path $ReleaseBinDir "InvestmentApp.exe"
if (-not (Test-Path $CompiledExe)) {
    throw "Could not find compiled executable at $CompiledExe"
}

Copy-Item -Path $CompiledExe -Destination $AppOutDir -Force
$CompiledConfig = Join-Path $ReleaseBinDir "InvestmentApp.exe.config"
if (Test-Path $CompiledConfig) {
    Copy-Item -Path $CompiledConfig -Destination $AppOutDir -Force
}

$StagedExe = Join-Path $AppOutDir "InvestmentApp.exe"

# 3. Code Signing Certificate Generation & Authenticode Digital Signature
Write-Host "[3/5] Generating / Loading Code Signing Certificate & Signing Executable..." -ForegroundColor Yellow
$CertSubject = "CN=$Publisher, O=$Publisher, C=DE"
$ExistingCert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert |
                Where-Object { $_.Subject -eq $CertSubject -and $_.NotAfter -gt (Get-Date) } |
                Select-Object -First 1

if (-not $ExistingCert) {
    $ExistingCert = New-SelfSignedCertificate `
        -Type CodeSigningCert `
        -Subject $CertSubject `
        -KeyAlgorithm RSA `
        -KeyLength 2048 `
        -HashAlgorithm SHA256 `
        -CertStoreLocation "Cert:\CurrentUser\My" `
        -NotAfter (Get-Date).AddYears(5) `
        -FriendlyName "$ProductName Code Signing Certificate"
}

$CerFile = Join-Path $DistDir "InvestPro_TrustedCertificate.cer"
$PfxFile = Join-Path $CertDir "InvestPro_CodeSigning.pfx"
$PfxPassword = ConvertTo-SecureString -String "InvestPro2026!" -Force -AsPlainText

Export-Certificate -Cert $ExistingCert -FilePath $CerFile -Force | Out-Null
Export-PfxCertificate -Cert $ExistingCert -FilePath $PfxFile -Password $PfxPassword -Force | Out-Null

# Sign the staged InvestmentApp.exe
$SignResult = Set-AuthenticodeSignature -FilePath $StagedExe -Certificate $ExistingCert -HashAlgorithm SHA256
Write-Host "      Signed InvestmentApp.exe (Thumbprint: $($ExistingCert.Thumbprint))" -ForegroundColor Green

# Create Portable ZIP
Compress-Archive -Path "$AppOutDir\*" -DestinationPath $PortableZip -Force

# 4. Compile Standalone Windows GUI Setup Wizard (InvestProTerminal_Setup_v1.0.0.exe)
Write-Host "[4/5] Building Standalone Windows Setup Installer ($SetupExeOut)..." -ForegroundColor Yellow

# Compress payload files into a memory zip to embed as a resource inside Setup.exe
$PayloadZip = Join-Path $PublishRoot "payload.zip"
Compress-Archive -Path "$AppOutDir\*" -DestinationPath $PayloadZip -Force

$SetupCsPath = Join-Path $PublishRoot "SetupProgram.cs"
$SetupCsCode = @"
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

[assembly: AssemblyTitle("InvestPro Terminal v$ShortVer Setup Wizard")]
[assembly: AssemblyDescription("Official Installer for InvestPro Portfolio Terminal v$ShortVer")]
[assembly: AssemblyCompany("$Publisher")]
[assembly: AssemblyProduct("$ProductName Installer")]
[assembly: AssemblyCopyright("Copyright © 2026 $Publisher")]
[assembly: AssemblyVersion("$AppVersion")]
[assembly: AssemblyFileVersion("$AppVersion")]

namespace InvestProSetup
{
    public class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            if (args != null && args.Length > 0 && args[0].Equals("--uninstall", StringComparison.OrdinalIgnoreCase))
            {
                RunUninstall();
                return;
            }

            var app = new Application();
            var win = new SetupWindow();
            app.Run(win);
        }

        private static void RunUninstall()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            var res = MessageBox.Show(
                "Are you sure you want to uninstall InvestPro Portfolio Terminal from this computer?\n\n(Your local investment database in AppData\\Local\\InvestmentPortfolioPro will be preserved.)",
                "Uninstall InvestPro Terminal",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (res != MessageBoxResult.Yes) return;

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\InvestProTerminal", false);
                string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "InvestPro Terminal.lnk");
                string startMenuLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "InvestPro Terminal.lnk");
                if (File.Exists(desktopLnk)) File.Delete(desktopLnk);
                if (File.Exists(startMenuLnk)) File.Delete(startMenuLnk);

                MessageBox.Show("InvestPro Terminal has been unregistered and shortcuts were removed.", "Uninstall Complete", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Uninstall notice: " + ex.Message, "Uninstall", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    public class SetupWindow : Window
    {
        private TextBox _pathBox;
        private CheckBox _desktopChk;
        private CheckBox _startMenuChk;
        private CheckBox _launchChk;
        private Button _installBtn;
        private TextBlock _statusText;

        public SetupWindow()
        {
            Title = "InvestPro Terminal v$ShortVer — Setup Wizard";
            Width = 560;
            Height = 465;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            Background = new SolidColorBrush(Color.FromRgb(11, 15, 25));
            Foreground = new SolidColorBrush(Color.FromRgb(248, 250, 252));
            FontFamily = new FontFamily("Segoe UI");

            string defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                "InvestProTerminal");

            var root = new Border
            {
                Margin = new Thickness(18),
                Padding = new Thickness(24, 22, 24, 20),
                Background = new SolidColorBrush(Color.FromRgb(22, 31, 51)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(38, 51, 77)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10)
            };

            var stack = new StackPanel();

            // Header
            var titleBlock = new TextBlock
            {
                Text = "◈  INVESTPRO TERMINAL — SETUP WIZARD",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(59, 130, 246))
            };
            stack.Children.Add(titleBlock);

            var subBlock = new TextBlock
            {
                Text = "Multi-Currency (EUR € · USD $ · INR ₹) Investment Database & Analytics Suite",
                FontSize = 12.5,
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                Margin = new Thickness(0, 4, 0, 14)
            };
            stack.Children.Add(subBlock);

            // Version & Signature Info Card
            var infoBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(15, 23, 42)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(38, 51, 77)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 0, 0, 16)
            };
            var infoStack = new StackPanel();
            infoStack.Children.Add(MakeInfoRow("Product Version:", "v$AppVersion (Release Build — .NET Framework 4.8.1)"));
            infoStack.Children.Add(MakeInfoRow("Publisher:", "$Publisher"));
            infoStack.Children.Add(MakeInfoRow("Digital Signature:", "SHA-256 Authenticode Signed Executable"));
            infoBorder.Child = infoStack;
            stack.Children.Add(infoBorder);

            // Install Location
            stack.Children.Add(new TextBlock
            {
                Text = "Installation Folder:",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                Margin = new Thickness(0, 0, 0, 6)
            });

            _pathBox = new TextBox
            {
                Text = defaultDir,
                Padding = new Thickness(10, 7, 10, 7),
                FontSize = 12.5,
                Background = new SolidColorBrush(Color.FromRgb(15, 23, 42)),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(59, 130, 246)),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 0, 14)
            };
            stack.Children.Add(_pathBox);

            // Options
            _desktopChk = MakeCheckBox("Create Desktop Shortcut (InvestPro Terminal)", true);
            _startMenuChk = MakeCheckBox("Create Windows Start Menu Shortcut & Register in Installed Apps", true);
            _launchChk = MakeCheckBox("Launch InvestPro Terminal immediately after installation", true);

            stack.Children.Add(_desktopChk);
            stack.Children.Add(_startMenuChk);
            stack.Children.Add(_launchChk);

            _statusText = new TextBlock
            {
                Text = "Ready to install on this PC.",
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129)),
                Margin = new Thickness(0, 12, 0, 12)
            };
            stack.Children.Add(_statusText);

            // Buttons
            var btnGrid = new Grid();
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var cancelBtn = new Button
            {
                Content = "Cancel",
                Padding = new Thickness(16, 9, 16, 9),
                Margin = new Thickness(0, 0, 10, 0),
                Background = new SolidColorBrush(Color.FromRgb(30, 41, 59)),
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(51, 65, 85)),
                Cursor = Cursors.Hand
            };
            cancelBtn.Click += (s, e) => Close();
            Grid.SetColumn(cancelBtn, 1);
            btnGrid.Children.Add(cancelBtn);

            _installBtn = new Button
            {
                Content = "Install InvestPro Terminal →",
                Padding = new Thickness(20, 9, 20, 9),
                FontWeight = FontWeights.Bold,
                Background = new SolidColorBrush(Color.FromRgb(37, 99, 235)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            _installBtn.Click += InstallBtn_Click;
            Grid.SetColumn(_installBtn, 2);
            btnGrid.Children.Add(_installBtn);

            stack.Children.Add(btnGrid);
            root.Child = stack;
            Content = root;
        }

        private static UIElement MakeInfoRow(string label, string val)
        {
            var g = new Grid { Margin = new Thickness(0, 2, 0, 2) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(125) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var l = new TextBlock { Text = label, FontSize = 11.5, Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)) };
            var v = new TextBlock { Text = val, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White };
            Grid.SetColumn(v, 1);
            g.Children.Add(l);
            g.Children.Add(v);
            return g;
        }

        private static CheckBox MakeCheckBox(string text, bool isChecked)
        {
            return new CheckBox
            {
                Content = new TextBlock { Text = text, Foreground = Brushes.White, FontSize = 12.5 },
                IsChecked = isChecked,
                Margin = new Thickness(0, 4, 0, 4)
            };
        }

        private void InstallBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _installBtn.IsEnabled = false;
                string targetDir = _pathBox.Text.Trim();
                Directory.CreateDirectory(targetDir);

                _statusText.Text = "Extracting signed application files...";

                // Extract embedded payload.zip
                var asm = Assembly.GetExecutingAssembly();
                using (Stream resStream = asm.GetManifestResourceStream("payload.zip"))
                {
                    if (resStream == null)
                        throw new InvalidOperationException("Embedded payload not found.");

                    string tempZip = Path.Combine(Path.GetTempPath(), "investpro_payload_" + Guid.NewGuid().ToString("N") + ".zip");
                    using (var fs = File.Create(tempZip))
                    {
                        resStream.CopyTo(fs);
                    }

                    using (ZipArchive archive = ZipFile.OpenRead(tempZip))
                    {
                        foreach (ZipArchiveEntry entry in archive.Entries)
                        {
                            if (string.IsNullOrEmpty(entry.Name)) continue;
                            string destFile = Path.Combine(targetDir, entry.Name);
                            entry.ExtractToFile(destFile, true);
                        }
                    }
                    File.Delete(tempZip);
                }

                string installedExe = Path.Combine(targetDir, "InvestmentApp.exe");
                string uninstallExe = Path.Combine(targetDir, "Uninstall.exe");
                File.Copy(Assembly.GetExecutingAssembly().Location, uninstallExe, true);

                // Create Shortcuts via WScript.Shell COM
                if (_desktopChk.IsChecked == true)
                {
                    string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "InvestPro Terminal.lnk");
                    CreateShortcut(desktopLnk, installedExe, targetDir, "InvestPro Multi-Currency Investment Terminal");
                }

                if (_startMenuChk.IsChecked == true)
                {
                    string startMenuLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "InvestPro Terminal.lnk");
                    CreateShortcut(startMenuLnk, installedExe, targetDir, "InvestPro Multi-Currency Investment Terminal");
                }

                // Register in Windows Installed Apps (Add/Remove Programs)
                using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\InvestProTerminal"))
                {
                    if (key != null)
                    {
                        key.SetValue("DisplayName", "$ProductName");
                        key.SetValue("DisplayVersion", "$ShortVer");
                        key.SetValue("Publisher", "$Publisher");
                        key.SetValue("DisplayIcon", installedExe);
                        key.SetValue("InstallLocation", targetDir);
                        key.SetValue("UninstallString", "\"" + uninstallExe + "\" --uninstall");
                        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                        key.SetValue("EstimatedSize", 250, RegistryValueKind.DWord);
                    }
                }

                _statusText.Text = "✔ Installation completed successfully!";

                if (_launchChk.IsChecked == true && File.Exists(installedExe))
                {
                    Process.Start(new ProcessStartInfo(installedExe) { WorkingDirectory = targetDir });
                }
                else
                {
                    MessageBox.Show("InvestPro Terminal v$ShortVer has been installed to:\n" + targetDir, "Installation Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                }

                Close();
            }
            catch (Exception ex)
            {
                _installBtn.IsEnabled = true;
                _statusText.Text = "Installation error: " + ex.Message;
                MessageBox.Show("Failed to install: " + ex.Message, "Setup Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void CreateShortcut(string shortcutPath, string targetExe, string workDir, string description)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            dynamic shell = Activator.CreateInstance(shellType);
            dynamic shortcut = shell.CreateShortcut(shortcutPath);
            shortcut.TargetPath = targetExe;
            shortcut.WorkingDirectory = workDir;
            shortcut.Description = description;
            shortcut.IconLocation = targetExe + ",0";
            shortcut.Save();
        }
    }
}
"@

Set-Content -Path $SetupCsPath -Value $SetupCsCode -Encoding UTF8

# Locate .NET Framework 4.x csc.exe compiler (built into every Windows 10/11 PC)
$CscPath = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$WpfDir  = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$IconPath = Join-Path $ProjectRoot "Assets\AppIcon.ico"

& $CscPath /nologo /target:winexe /optimize+ `
    /win32icon:"$IconPath" `
    /out:$SetupExeOut `
    /r:"$WpfDir\PresentationFramework.dll" `
    /r:"$WpfDir\PresentationCore.dll" `
    /r:"$WpfDir\WindowsBase.dll" `
    /r:"System.Xaml.dll" `
    /r:"System.IO.Compression.dll" `
    /r:"System.IO.Compression.FileSystem.dll" `
    /r:"Microsoft.CSharp.dll" `
    /res:"$PayloadZip,payload.zip" `
    $SetupCsPath

if ($LASTEXITCODE -ne 0 -or -not (Test-Path $SetupExeOut)) {
    throw "Failed to compile Setup Installer executable."
}

# Digitally Sign the Setup Installer Executable as well
Set-AuthenticodeSignature -FilePath $SetupExeOut -Certificate $ExistingCert -HashAlgorithm SHA256 | Out-Null
Write-Host "      Compiled & Digitally Signed Setup Wizard: $SetupExeOut" -ForegroundColor Green

# Clean temporary build files
Remove-Item -Force $PayloadZip, $SetupCsPath -ErrorAction SilentlyContinue

# 5. Create Helper Script & Readme for Target PC
Write-Host "[5/5] Creating Target PC Certificate Installer & Distribution Bundle..." -ForegroundColor Yellow

$TrustBatPath = Join-Path $DistDir "1_Optional_Trust_Certificate_On_New_PC.bat"
$TrustBatContent = @"
@echo off
title Install InvestPro Digital Signature Certificate
echo Installing InvestPro Financial Systems Code Signing Certificate for Current User...
certutil -user -addstore Root "%~dp0InvestPro_TrustedCertificate.cer"
certutil -user -addstore TrustedPublisher "%~dp0InvestPro_TrustedCertificate.cer"
echo.
echo Certificate installed! You can now run InvestProTerminal_Setup_v$ShortVer.exe with a verified signature.
pause
"@
Set-Content -Path $TrustBatPath -Value $TrustBatContent -Encoding ASCII

$ReadmePath = Join-Path $DistDir "README_INSTALL_ON_ANOTHER_PC.txt"
$ReadmeContent = @"
========================================================================
  INVESTPRO PORTFOLIO TERMINAL v$ShortVer - INSTALLATION GUIDE
  Publisher : $Publisher
  Version   : $AppVersion
  Framework : .NET Framework 4.8.1 (Pre-installed on Windows 10 & 11)
========================================================================

FILES INCLUDED IN THIS FOLDER:
1. InvestProTerminal_Setup_v$ShortVer.exe
   - Self-contained Windows Setup Wizard (digitally signed with SHA-256).
   - Installs InvestPro Terminal, creates Desktop & Start Menu shortcuts,
     and registers the app in Windows Installed Apps (Add/Remove Programs).

2. InvestPro_TrustedCertificate.cer & 1_Optional_Trust_Certificate_On_New_PC.bat
   - Optional: Run '1_Optional_Trust_Certificate_On_New_PC.bat' on the
     target PC before running Setup if you want Windows to recognize the
     self-signed publisher certificate in CurrentUser Trusted Publishers.

DEFAULT APPLICATION LOGIN CREDENTIALS:
   - Username : 1
   - Password : 1
========================================================================
"@
Set-Content -Path $ReadmePath -Value $ReadmeContent -Encoding UTF8

# Package the entire Transfer_To_Another_PC folder into a single distributable ZIP
Compress-Archive -Path "$DistDir\*" -DestinationPath $FullBundleZip -Force

Write-Host ""
Write-Host "====================================================================" -ForegroundColor Green
Write-Host "  PUBLISH, CODE SIGNING & INSTALLER CREATION SUCCEEDED!             " -ForegroundColor Green
Write-Host "====================================================================" -ForegroundColor Green
Write-Host "  1. Windows Setup Wizard (.exe) : $SetupExeOut" -ForegroundColor White
Write-Host "  2. Full Distribution ZIP       : $FullBundleZip" -ForegroundColor White
Write-Host "  3. Code Signing Certificate    : $CerFile" -ForegroundColor White
Write-Host "  4. Digital Signature Thumbprint: $($ExistingCert.Thumbprint)" -ForegroundColor White
