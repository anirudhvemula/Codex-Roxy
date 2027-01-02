$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $root 'build.ps1')
$testExe = Join-Path $outDir 'ActivitiesTest.exe'
$refs += "/r:$wpf\UIAutomationProvider.dll"
$testSources = Get-ChildItem -LiteralPath (Join-Path $root 'tests') -Filter '*.cs' -File | Select-Object -ExpandProperty FullName
& $compiler /nologo /codepage:65001 /target:exe /main:TestRunner /platform:x64 /optimize+ "/out:$testExe" @refs @frames @sources @testSources
if ($LASTEXITCODE) { throw 'Activity test build failed' }
& $testExe
if ($LASTEXITCODE) { throw 'Activity checks failed' }
