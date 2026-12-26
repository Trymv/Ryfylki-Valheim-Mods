# Copies the built mod to the r2modman profile from RyfylkiBuildingTools.local.props. Close Valheim first.
$ErrorActionPreference = 'Stop'
[xml]$settings = Get-Content (Join-Path $PSScriptRoot 'RyfylkiBuildingTools.local.props')
$profileFolder = $settings.Project.PropertyGroup.ProfileFolder.Replace('$(AppData)', $env:APPDATA)
$pluginsFolder = Join-Path $profileFolder 'BepInEx\plugins'
$modFolder = Join-Path $pluginsFolder 'RyfylkiBuildingTools'
New-Item -ItemType Directory -Force $modFolder | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'build\mod\RyfylkiBuildingTools.dll') $modFolder -Force

# Earlier versions had other names. With two installed, every click would build twice.
foreach ($oldName in 'SimsBuilding', 'SimHeim') {
    $oldModFolder = Join-Path $pluginsFolder $oldName
    $oldModFile = Join-Path $oldModFolder "$oldName.dll"
    if (Test-Path $oldModFile) {
        Remove-Item $oldModFile
        if (-not (Get-ChildItem $oldModFolder -Force)) { Remove-Item $oldModFolder }
    }
}
Get-ChildItem $pluginsFolder -Recurse -File | Select-Object FullName, Length, LastWriteTime | Format-List
