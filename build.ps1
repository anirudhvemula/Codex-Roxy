$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$wpf = Join-Path (Split-Path -Parent $compiler) 'WPF'
$refs = @('/r:System.Web.Extensions.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll',
          '/r:System.Xaml.dll', "/r:$wpf\PresentationCore.dll", "/r:$wpf\PresentationFramework.dll",
          "/r:$wpf\WindowsBase.dll", "/r:$wpf\UIAutomationClient.dll", "/r:$wpf\UIAutomationTypes.dll")
$frames = @("/res:$PSScriptRoot\assets\spritesheet.png,poses.png")
$frames += foreach ($n in 0..5) {
    "/res:$PSScriptRoot\assets\type$n.png,typing$n"
}
foreach ($effect in 'bark','keys','toy') {
    $frames += "/res:$PSScriptRoot\assets\$effect.wav,$effect.wav"
}
$frames += "/res:$PSScriptRoot\assets\Roxy.ico,roxy.ico"
$sources = Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' -File |
    Select-Object -ExpandProperty FullName
$outDir = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
& $compiler /nologo /codepage:65001 /target:winexe "/win32manifest:$PSScriptRoot\src\app.manifest" /platform:x64 /optimize+ "/win32icon:$PSScriptRoot\assets\Roxy.ico" "/out:$outDir\Roxy.exe" @refs @frames @sources
if ($LASTEXITCODE -ne 0) { throw 'Roxy build failed.' }
Write-Output "Built $outDir\Roxy.exe"
