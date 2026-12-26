# Copies the built mod to the r2modman profile from RyfylkiCreative.local.props. Close Valheim first.
$ErrorActionPreference = 'Stop'
[xml]$settings = Get-Content (Join-Path $PSScriptRoot 'RyfylkiCreative.local.props')
$profileFolder = $settings.Project.PropertyGroup.ProfileFolder.Replace('$(AppData)', $env:APPDATA)
$builtMod = Join-Path $PSScriptRoot 'build\mod\RyfylkiCreative.dll'
[xml]$project = Get-Content (Join-Path $PSScriptRoot 'RyfylkiCreative.csproj')
$wantedVersion = ([string]$project.Project.PropertyGroup.Version).Trim()
$builtVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo($builtMod).FileVersion
if ($builtVersion -ne "$wantedVersion.0") { throw "The built mod is version $builtVersion, but the project is $wantedVersion. Build it first, as in README.md." }
$modFolder = Join-Path $profileFolder 'BepInEx\plugins\RyfylkiCreative'
New-Item -ItemType Directory -Force $modFolder | Out-Null
Copy-Item $builtMod $modFolder -Force
Get-ChildItem $modFolder -File | Select-Object FullName, Length, LastWriteTime | Format-List
