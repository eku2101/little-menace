$ErrorActionPreference = 'Stop'
$desktopSource = Join-Path $PSScriptRoot 'desktop'
$disabledFlag = Join-Path $desktopSource 'desktop-disabled.flag'
if (-not (Test-Path -LiteralPath $disabledFlag)) {
    throw 'Restore desktop/desktop-disabled.flag before packaging the archived app.'
}
& (Join-Path $desktopSource 'build.ps1')
$downloadDirectory = Join-Path $PSScriptRoot 'downloads'
New-Item -ItemType Directory -Path $downloadDirectory -Force | Out-Null
$packageFiles = @('LittleMenace.exe','Behavior.cs','BuddyArt.cs','LittleMenace.cs','build.ps1','START-HERE.txt','desktop-disabled.flag') | ForEach-Object { Join-Path $desktopSource $_ }
$archivePath = Join-Path $downloadDirectory 'little-menace-windows.zip'
Compress-Archive -LiteralPath $packageFiles -DestinationPath $archivePath -Force
Write-Output ('Saved disabled Windows package: ' + $archivePath)
