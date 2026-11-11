$ErrorActionPreference = 'Stop'
$frameworkDirectory = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compilerPath = Join-Path $frameworkDirectory 'csc.exe'
$wpfDirectory = Join-Path $frameworkDirectory 'WPF'
$references = @(
    (Join-Path $wpfDirectory 'PresentationFramework.dll'),
    (Join-Path $wpfDirectory 'PresentationCore.dll'),
    (Join-Path $wpfDirectory 'WindowsBase.dll'),
    (Join-Path $frameworkDirectory 'System.Xaml.dll'),
    (Join-Path $frameworkDirectory 'System.Windows.Forms.dll'),
    (Join-Path $frameworkDirectory 'System.Drawing.dll')
)
$arguments = @('/nologo', '/target:winexe', '/optimize+', ('/out:' + (Join-Path $PSScriptRoot 'LittleMenace.exe')))
foreach ($reference in $references) { $arguments += '/reference:' + $reference }
$arguments += @((Join-Path $PSScriptRoot 'Behavior.cs'), (Join-Path $PSScriptRoot 'BuddyArt.cs'), (Join-Path $PSScriptRoot 'LittleMenace.cs'))
& $compilerPath @arguments
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Write-Output 'Built LittleMenace.exe using the Windows .NET Framework.'
