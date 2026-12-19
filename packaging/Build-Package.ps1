# ============================================================
#  AutoCODE - Package builder
#  Builds AutoCODE and assembles the ready-to-install package:
#
#    dist/AutoCODE_v<version>/
#        Install-AutoCODE.ps1   (installer, pointed at bin/)
#        PackageContents.xml    (AutoCAD bundle manifest)
#        INSTALL.txt
#        bin/                   (Release build, without .pdb files)
#    dist/AutoCODE_v<version>.zip
#    dist/AutoCODE_v<version>.zip.sha256
#
#  Usage:   pwsh ./packaging/Build-Package.ps1
#           pwsh ./packaging/Build-Package.ps1 -Tag v1.0.0    # fails if the tag doesn't match the version
#
#  The version comes from <Version> in src/AutoCODE/AutoCODE.csproj;
#  PackageContents.xml must carry the same AppVersion.
# ============================================================

param(
    [string]$Tag = "",
    [string]$OutputDir = "",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"

$RepoRoot    = Split-Path -Parent $PSScriptRoot
$ProjectDir  = Join-Path $RepoRoot "src/AutoCODE"
$ProjectFile = Join-Path $ProjectDir "AutoCODE.csproj"
$Manifest    = Join-Path $ProjectDir "PackageContents.xml"
$BuildOutput = Join-Path $ProjectDir "bin/Release"
if (-not $OutputDir) { $OutputDir = Join-Path $RepoRoot "dist" }

function Fail([string]$Message) {
    Write-Host "::error::$Message"
    throw $Message
}

# ---- Version checks ----
$version = ([xml](Get-Content -Raw $ProjectFile)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) { Fail "No <Version> in $ProjectFile" }

$manifestVersion = ([xml](Get-Content -Raw $Manifest)).ApplicationPackage.AppVersion
if ($manifestVersion -ne $version) {
    Fail "PackageContents.xml AppVersion ($manifestVersion) does not match AutoCODE.csproj Version ($version)"
}

if ($Tag) {
    $tagVersion = $Tag -replace '^refs/tags/', '' -replace '^v', ''
    if ($tagVersion -ne $version) {
        Fail "Tag $Tag does not match the project version $version. Update <Version> in AutoCODE.csproj and AppVersion in PackageContents.xml first."
    }
}

$PackageName = "AutoCODE_v$version"
$PackageDir  = Join-Path $OutputDir $PackageName
$ZipPath     = Join-Path $OutputDir "$PackageName.zip"
Write-Host "Packaging AutoCODE $version -> $ZipPath"

# ---- Build ----
if (-not $SkipBuild) {
    dotnet build $ProjectFile -c Release --nologo
    if ($LASTEXITCODE -ne 0) { Fail "dotnet build failed (exit code $LASTEXITCODE)" }
}
if (-not (Test-Path (Join-Path $BuildOutput "AutoCODE.dll"))) { Fail "AutoCODE.dll not found in $BuildOutput" }

# ---- Assemble the package folder ----
if (Test-Path $PackageDir) { Remove-Item $PackageDir -Recurse -Force }
if (Test-Path $ZipPath) { Remove-Item $ZipPath -Force }
$binDir = Join-Path $PackageDir "bin"
New-Item -ItemType Directory -Path $binDir -Force | Out-Null

Copy-Item (Join-Path $BuildOutput "*") -Destination $binDir -Recurse -Force
Get-ChildItem $binDir -Recurse -Filter "*.pdb" | Remove-Item -Force
Copy-Item $Manifest -Destination $PackageDir

# The packaged installer is the repository installer, reading from bin/
# next to it instead of the source tree's build output.
$installer = Get-Content -Raw (Join-Path $RepoRoot "Install-AutoCODE.ps1")
$replacements = [ordered]@{
    '#  AutoCODE - AutoCAD 2024 code editor'                                   = "#  AutoCODE v$version - AutoCAD 2024 code editor"
    '$SourceDir      = Join-Path $ScriptDir "src\AutoCODE\bin\Release"'        = '$SourceDir      = Join-Path $ScriptDir "bin"'
    '$SourceManifest = Join-Path $ScriptDir "src\AutoCODE\PackageContents.xml"' = '$SourceManifest = Join-Path $ScriptDir "PackageContents.xml"'
}
foreach ($from in $replacements.Keys) {
    if (-not $installer.Contains($from)) { Fail "Install-AutoCODE.ps1 no longer contains: $from" }
    $installer = $installer.Replace($from, $replacements[$from])
}
# "$$" is a literal "$" in a regex replacement.
$installer = [regex]::Replace($installer, '(?m)^\$AppVersion\s*=\s*"[^"]*"', '$$AppVersion     = "' + $version + '"')
Set-Content -Path (Join-Path $PackageDir "Install-AutoCODE.ps1") -Value $installer -NoNewline -Encoding utf8

$installText = (Get-Content -Raw (Join-Path $PSScriptRoot "INSTALL.txt")).Replace("{{VERSION}}", $version)
Set-Content -Path (Join-Path $PackageDir "INSTALL.txt") -Value $installText -NoNewline -Encoding utf8

# ---- Check the package ----
$required = @("Install-AutoCODE.ps1", "PackageContents.xml", "INSTALL.txt", "bin/AutoCODE.dll",
              "bin/libs/Microsoft.CodeAnalysis.CSharp.dll", "bin/libs/ICSharpCode.AvalonEdit.dll")
foreach ($file in $required) {
    if (-not (Test-Path (Join-Path $PackageDir $file))) { Fail "Package is missing $file" }
}
$samples = @(Get-ChildItem (Join-Path $binDir "DefaultScripts") -Filter "*.cs").Count
if ($samples -eq 0) { Fail "Package has no sample scripts" }

$parseErrors = $null
[System.Management.Automation.Language.Parser]::ParseFile((Join-Path $PackageDir "Install-AutoCODE.ps1"), [ref]$null, [ref]$parseErrors) | Out-Null
if ($parseErrors.Count -gt 0) { Fail "Packaged installer has syntax errors: $($parseErrors[0])" }

# ---- Zip (one top-level AutoCODE_v<version> folder) ----
Compress-Archive -Path $PackageDir -DestinationPath $ZipPath -CompressionLevel Optimal
$hash = (Get-FileHash $ZipPath -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -Path "$ZipPath.sha256" -Value "$hash  $PackageName.zip" -Encoding ascii

$fileCount = @(Get-ChildItem $PackageDir -Recurse -File).Count
Write-Host "Built $ZipPath ($fileCount files, $samples sample scripts)"
Write-Host "SHA-256: $hash"

# Hand the results to the next GitHub Actions steps.
if ($env:GITHUB_OUTPUT) {
    Add-Content -Path $env:GITHUB_OUTPUT -Value "version=$version"
    Add-Content -Path $env:GITHUB_OUTPUT -Value "package_name=$PackageName"
    Add-Content -Path $env:GITHUB_OUTPUT -Value "package_dir=$PackageDir"
    Add-Content -Path $env:GITHUB_OUTPUT -Value "zip=$ZipPath"
    Add-Content -Path $env:GITHUB_OUTPUT -Value "sha256=$hash"
}
