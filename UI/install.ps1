# Copies the built mod to the r2modman profile from RyfylkiUI.local.props. Close Valheim first.
$ErrorActionPreference = 'Stop'
[xml]$settings = Get-Content (Join-Path $PSScriptRoot 'RyfylkiUI.local.props')
$profileFolder = $settings.Project.PropertyGroup.ProfileFolder.Replace('$(AppData)', $env:APPDATA)
$modFolder = Join-Path $profileFolder 'BepInEx\plugins\RyfylkiUI'
New-Item -ItemType Directory -Force $modFolder | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'build\mod\RyfylkiUI.dll') $modFolder -Force
Get-ChildItem $modFolder -File | Select-Object FullName, Length, LastWriteTime | Format-List
