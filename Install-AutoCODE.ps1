# ============================================================
#  AutoCODE - AutoCAD 2024 code editor  |  No-Admin Installer
#  Author: Irfan Irwanuddin
# ============================================================
#
#  Usage:   Right-click -> "Run with PowerShell"
#           or:  powershell -ExecutionPolicy Bypass -File Install-AutoCODE.ps1
#
#  To uninstall:  powershell -ExecutionPolicy Bypass -File Install-AutoCODE.ps1 -Uninstall
#
#  Close AutoCAD first. The add-in always goes into the same bundle folder
#  (%APPDATA%\Autodesk\ApplicationPlugins\AutoCODE.bundle), which AutoCAD's
#  Autoloader reads at startup, and registers it in AutoCAD's own startup list
#  (HKCU\...\Applications\AutoCODE) as well. The new files are copied next to it first and
#  swapped in only once they are complete; if anything fails, the previous
#  install is left as it was.
#
# ============================================================

param(
    [switch]$Uninstall,
    [switch]$Silent
)

$ErrorActionPreference = "Stop"

# ---- Configuration ----
$AppName        = "AutoCODE"
$DisplayName    = "AutoCODE"
$DllName        = "AutoCODE"
$AppVersion     = "1.0.0"
$AcadVersion    = "2024"
$AcadRelease    = "R24.3"        # AutoCAD 2024 (and its verticals) registry release key
$PluginsRoot    = Join-Path $env:APPDATA "Autodesk\ApplicationPlugins"
$BundleFolder   = Join-Path $PluginsRoot "$AppName.bundle"
$StagingFolder  = Join-Path $PluginsRoot "$AppName.bundle.new"
$ContentsFolder = Join-Path $BundleFolder "Contents"
$ScriptDir      = Split-Path -Parent $MyInvocation.MyCommand.Definition
$SourceDir      = Join-Path $ScriptDir "src\AutoCODE\bin\Release"
$SourceManifest = Join-Path $ScriptDir "src\AutoCODE\PackageContents.xml"

# ---- Helpers ----
function Write-Banner {
    Write-Host ""
    Write-Host "  ======================================" -ForegroundColor Cyan
    Write-Host "    $DisplayName v$AppVersion"              -ForegroundColor Cyan
    Write-Host "    Code editor for AutoCAD automation"     -ForegroundColor Cyan
    Write-Host "    Installer for AutoCAD $AcadVersion"     -ForegroundColor Cyan
    Write-Host "  ======================================" -ForegroundColor Cyan
    Write-Host ""
}

function Test-AutoCADRunning {
    return [bool](Get-Process -Name "acad" -ErrorAction SilentlyContinue)
}

function Exit-Installer([int]$Code) {
    Write-Host ""
    if (-not $Silent) { Read-Host "  Press Enter to exit" }
    exit $Code
}

# AutoCAD locks the add-in's files while it runs, so wait until it is closed.
function Wait-AutoCADClosed([string]$Action) {
    while (Test-AutoCADRunning) {
        Write-Host "  [!] AutoCAD is running. Save your work and close every AutoCAD window to $Action." -ForegroundColor Yellow
        if ($Silent) {
            Write-Host "      Run this again once AutoCAD is closed." -ForegroundColor Yellow
            Exit-Installer 1
        }
        $answer = Read-Host "      Press Enter when AutoCAD is closed, or type Q to cancel"
        if ($answer -in @("Q", "q")) {
            Write-Host "  Cancelled. Nothing was changed." -ForegroundColor Yellow
            Exit-Installer 0
        }
        Start-Sleep -Seconds 2   # give AutoCAD a moment to release its files
    }
}

# The registry keys holding the system variables of every AutoCAD 2024 profile
# (AutoCAD, Civil 3D, Map 3D, ...). They exist once AutoCAD has run once.
function Get-AcadProfileVariableKeys {
    $root = "HKCU:\Software\Autodesk\AutoCAD\$AcadRelease"
    if (-not (Test-Path $root)) { return @() }
    Get-ChildItem $root -ErrorAction SilentlyContinue | ForEach-Object {
        $profiles = Join-Path $_.PSPath "Profiles"
        if (Test-Path $profiles) {
            Get-ChildItem $profiles -ErrorAction SilentlyContinue | ForEach-Object {
                $vars = Join-Path $_.PSPath "Variables"
                if (Test-Path $vars) { $vars }
            }
        }
    }
}

# AutoCAD's SECURELOAD only loads DLLs silently from trusted folders. Adding
# the bundle's Contents folder to TRUSTEDPATHS avoids the "Load / Always Load"
# security prompt at every start.
function Set-TrustedPath([bool]$Add) {
    $changed = 0
    foreach ($key in Get-AcadProfileVariableKeys) {
        $current = (Get-ItemProperty -Path $key -Name TRUSTEDPATHS -ErrorAction SilentlyContinue).TRUSTEDPATHS
        $entries = @()
        if ($current) { $entries = $current -split ';' | Where-Object { $_ -ne '' } }
        $others  = @($entries | Where-Object { $_.TrimEnd('\') -notlike "$ContentsFolder*" })
        $new     = if ($Add) { $others + "$ContentsFolder\..." } else { $others }
        $value   = ($new -join ';')
        if (-not $current -and -not $value) { continue }
        if ($value -ne $current) {
            Set-ItemProperty -Path $key -Name TRUSTEDPATHS -Value $value
            $changed++
        }
    }
    return $changed
}

# The registry key of every installed AutoCAD 2024 product for this user
# (e.g. ACAD-7101:409 for AutoCAD 2024 English). They exist once AutoCAD has run once.
function Get-AcadProductKeys {
    $root = "HKCU:\Software\Autodesk\AutoCAD\$AcadRelease"
    if (-not (Test-Path $root)) { return @() }
    Get-ChildItem $root -ErrorAction SilentlyContinue |
        Where-Object { $_.PSChildName -like 'ACAD-*' } |
        ForEach-Object { $_.PSPath }
}

# Registers AutoCODE.dll in each product's Applications key, AutoCAD's own
# list of add-ins to load at startup (LOADCTRLS = 2). This loads AutoCODE even
# where the Autoloader skips bundles in %APPDATA%. AutoCODE ignores a second
# load, so the bundle and this entry can both be present.
function Set-StartupLoader([bool]$Add) {
    $changed = 0
    $dll = Join-Path $ContentsFolder "$DllName.dll"
    foreach ($product in Get-AcadProductKeys) {
        $apps = Join-Path $product "Applications"
        $key  = Join-Path $apps $AppName
        if ($Add) {
            if (-not (Test-Path $apps)) { New-Item -Path $apps | Out-Null }
            if (-not (Test-Path $key))  { New-Item -Path $key  | Out-Null }
            New-ItemProperty -Path $key -Name "DESCRIPTION" -Value "$DisplayName - C# code editor for AutoCAD" -PropertyType String -Force | Out-Null
            New-ItemProperty -Path $key -Name "LOADER"      -Value $dll -PropertyType String -Force | Out-Null
            New-ItemProperty -Path $key -Name "LOADCTRLS"   -Value 2    -PropertyType DWord  -Force | Out-Null
            New-ItemProperty -Path $key -Name "MANAGED"     -Value 1    -PropertyType DWord  -Force | Out-Null
            $changed++
        } elseif (Test-Path $key) {
            Remove-Item -Path $key -Recurse -Force
            $changed++
        }
    }
    return $changed
}

# ---- Uninstall ----
if ($Uninstall) {
    Write-Banner
    Wait-AutoCADClosed "uninstall $DisplayName"
    Write-Host "  Uninstalling $DisplayName..." -ForegroundColor Yellow
    Write-Host ""

    $removed = $false
    foreach ($folder in @($BundleFolder, $StagingFolder)) {
        if (Test-Path -LiteralPath $folder) {
            Remove-Item -LiteralPath $folder -Recurse -Force
            $removed = $true
        }
    }
    if ($removed) { Write-Host "  [OK] Removed plugin bundle" -ForegroundColor Green }

    try {
        if ((Set-TrustedPath $false) -gt 0) { Write-Host "  [OK] Removed AutoCAD trusted path" -ForegroundColor Green }
    } catch { }
    try {
        if ((Set-StartupLoader $false) -gt 0) { Write-Host "  [OK] Removed AutoCAD startup entry" -ForegroundColor Green }
    } catch { }

    Write-Host ""
    if ($removed) {
        Write-Host "  $DisplayName has been uninstalled." -ForegroundColor Green
        Write-Host "  Your scripts are kept in $env:APPDATA\AutoCODE\Scripts" -ForegroundColor DarkGray
    } else {
        Write-Host "  $DisplayName was not installed." -ForegroundColor Yellow
    }
    Exit-Installer 0
}

# ---- Install ----
Write-Banner

# Validate source exists
if (-not (Test-Path (Join-Path $SourceDir "$DllName.dll"))) {
    Write-Host "  [ERROR] Build output not found at:" -ForegroundColor Red
    Write-Host "          $SourceDir" -ForegroundColor Red
    Write-Host ""
    Write-Host "  The 'bin' folder with compiled files is missing." -ForegroundColor Yellow
    Write-Host "  Please ensure this installer package is complete." -ForegroundColor Yellow
    Exit-Installer 1
}

$template = $SourceManifest
if (-not (Test-Path -LiteralPath $template)) { $template = Join-Path $SourceDir "PackageContents.xml" }
if (-not (Test-Path -LiteralPath $template)) {
    Write-Host "  [ERROR] PackageContents.xml manifest not found in the package." -ForegroundColor Red
    Exit-Installer 1
}

# Show install info
Write-Host "  Install location:"
Write-Host "    Bundle:   $BundleFolder" -ForegroundColor Gray
Write-Host "    Manifest: $BundleFolder\PackageContents.xml" -ForegroundColor Gray
Write-Host "    Scripts:  $env:APPDATA\AutoCODE\Scripts" -ForegroundColor Gray
Write-Host ""

if (-not $Silent) {
    $confirm = Read-Host "  Proceed with installation? (Y/n)"
    if ($confirm -and $confirm -notin @("Y", "y", "yes", "")) {
        Write-Host "  Installation cancelled." -ForegroundColor Yellow
        exit 0
    }
    Write-Host ""
}

Wait-AutoCADClosed "install $DisplayName"

# Step 1: Build the new bundle in a staging folder next to the bundle folder
if (Test-Path -LiteralPath $StagingFolder) {
    Remove-Item -LiteralPath $StagingFolder -Recurse -Force
}
$StagedContents = Join-Path $StagingFolder "Contents"
New-Item -ItemType Directory -Path $StagedContents -Force | Out-Null
try {
    Copy-Item "$SourceDir\*" -Destination $StagedContents -Recurse -Force -Exclude "PackageContents.xml", "*.pdb"
    Copy-Item -LiteralPath $template -Destination (Join-Path $StagingFolder "PackageContents.xml") -Force
    # Files from a downloaded zip carry a "from the internet" mark that stops
    # .NET Framework from loading them inside AutoCAD.
    Get-ChildItem -LiteralPath $StagingFolder -Recurse -File | Unblock-File -ErrorAction SilentlyContinue
} catch {
    Remove-Item -LiteralPath $StagingFolder -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "  [ERROR] Could not copy the plugin files: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "          Nothing was changed." -ForegroundColor Red
    Exit-Installer 1
}
Write-Host "  [OK] Copied plugin files" -ForegroundColor Green

# Step 2: Sign the DLL if a code signing certificate is available
$StagedDll = Join-Path $StagedContents "$DllName.dll"
$cert = $null
try {
    $cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert -ErrorAction SilentlyContinue |
        Where-Object { $_.Subject -like "*Design Automation Initiatives*" -or $_.Subject -like "*Design Digitalisation Initiatives*" -or $_.Subject -like "*Irfan Irwanuddin*" } |
        Select-Object -First 1
} catch {
    $cert = $null   # no certificate store available: install unsigned
}

if ($cert) {
    $sig = Set-AuthenticodeSignature -FilePath $StagedDll -Certificate $cert -HashAlgorithm SHA256 -TimestampServer "http://timestamp.digicert.com" -ErrorAction SilentlyContinue
    if ($sig.Status -eq "Valid") {
        Write-Host "  [OK] Code-signed $DllName.dll" -ForegroundColor Green
    } else {
        Write-Host "  [--] Code signing skipped (cert not fully trusted)" -ForegroundColor DarkGray
    }
} else {
    Write-Host "  [--] Code signing skipped (no certificate found)" -ForegroundColor DarkGray
}

# Step 3: Swap the staged bundle in. This also clears out an older install.
New-Item -ItemType Directory -Path $PluginsRoot -Force | Out-Null
if (Test-Path -LiteralPath $BundleFolder) {
    try {
        Remove-Item -LiteralPath $BundleFolder -Recurse -Force
    } catch {
        Remove-Item -LiteralPath $StagingFolder -Recurse -Force -ErrorAction SilentlyContinue
        Write-Host "  [ERROR] The previous install could not be removed: $($_.Exception.Message)" -ForegroundColor Red
        Write-Host "          A program may still be using it. Restart Windows, then run this again." -ForegroundColor Red
        Exit-Installer 1
    }
}
Move-Item -LiteralPath $StagingFolder -Destination $BundleFolder
Write-Host "  [OK] Installed plugin bundle and PackageContents.xml manifest" -ForegroundColor Green

# Step 4: Trust the bundle folder in every AutoCAD 2024 profile
try {
    $profiles = Set-TrustedPath $true
    if ($profiles -gt 0) {
        Write-Host "  [OK] Added the bundle to AutoCAD's trusted paths ($profiles profile(s))" -ForegroundColor Green
    } elseif (@(Get-AcadProfileVariableKeys).Count -gt 0) {
        Write-Host "  [--] Bundle already in AutoCAD's trusted paths" -ForegroundColor DarkGray
    } else {
        Write-Host "  [--] No AutoCAD $AcadVersion profile yet: on first start, choose 'Always Load' if AutoCAD asks" -ForegroundColor DarkGray
    }
} catch {
    Write-Host "  [--] Trusted path not set ($($_.Exception.Message)): choose 'Always Load' if AutoCAD asks" -ForegroundColor DarkGray
}

# Step 5: Register AutoCODE in AutoCAD's startup list, in every AutoCAD 2024 product
try {
    $products = Set-StartupLoader $true
    if ($products -gt 0) {
        Write-Host "  [OK] Registered AutoCODE to load at AutoCAD startup ($products product(s))" -ForegroundColor Green
    } else {
        Write-Host "  [--] No AutoCAD $AcadVersion found for this user yet: start AutoCAD once, then run this installer again" -ForegroundColor Yellow
        Write-Host "       (the bundle may still load by itself; if AUTOCODE is an unknown command, re-run the installer)" -ForegroundColor DarkGray
    }
} catch {
    Write-Host "  [!] Could not register the startup entry: $($_.Exception.Message)" -ForegroundColor Yellow
}

# Step 6: Seed default script gallery files into the user script folder
$defaultScriptDir = Join-Path $SourceDir 'DefaultScripts'
$scriptUserFolder = Join-Path $env:APPDATA 'AutoCODE\Scripts'
if (-not (Test-Path $scriptUserFolder)) {
    New-Item -ItemType Directory -Path $scriptUserFolder -Force | Out-Null
}

if (Test-Path $defaultScriptDir) {
    # Copy any default scripts the user does not have yet; never overwrite existing files.
    # (AutoCODE updates untouched copies of samples that were later corrected.)
    $added = 0
    foreach ($file in Get-ChildItem -Path $defaultScriptDir -Filter '*.cs' -File) {
        $target = Join-Path $scriptUserFolder $file.Name
        if (-not (Test-Path -LiteralPath $target)) {
            Copy-Item -LiteralPath $file.FullName -Destination $target
            $added++
        }
    }
    if ($added -gt 0) {
        Write-Host "  [OK] Added $added default script(s) to $scriptUserFolder" -ForegroundColor Green
    } else {
        Write-Host "  [--] Default scripts already present; existing user scripts preserved" -ForegroundColor DarkGray
    }
} else {
    Write-Host "  [--] Default scripts folder not found; gallery will start empty" -ForegroundColor DarkGray
}

# Done
Write-Host ""
Write-Host "  ======================================" -ForegroundColor Green
Write-Host "    Installation complete!" -ForegroundColor Green
Write-Host "  ======================================" -ForegroundColor Green
Write-Host ""
Write-Host "  Launch AutoCAD $AcadVersion to use $DisplayName v$AppVersion." -ForegroundColor White
Write-Host "  The plugin will appear under the 'AutoCODE' ribbon tab (or type AUTOCODE)." -ForegroundColor White
Exit-Installer 0
