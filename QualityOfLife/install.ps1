# Copies the built mod to the r2modman profile from RyfylkiQualityOfLife.local.props. Close Valheim first.
$ErrorActionPreference = 'Stop'
[xml]$settings = Get-Content (Join-Path $PSScriptRoot 'RyfylkiQualityOfLife.local.props')
$profileFolder = $settings.Project.PropertyGroup.ProfileFolder.Replace('$(AppData)', $env:APPDATA)
$modFolder = Join-Path $profileFolder 'BepInEx\plugins\RyfylkiQualityOfLife'
New-Item -ItemType Directory -Force $modFolder | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'build\mod\RyfylkiQualityOfLife.dll') $modFolder -Force
Get-ChildItem $modFolder -File | Select-Object FullName, Length, LastWriteTime | Format-List
