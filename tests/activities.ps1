$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $root 'build.ps1')
$testExe = Join-Path $outDir 'ActivitiesTest.exe'
$testSource = Join-Path $root 'tests\ActivitiesTest.cs'
& $compiler /nologo /codepage:65001 /target:exe /main:TestRunner /platform:x64 /optimize+ "/out:$testExe" @refs @frames @sources $testSource
if ($LASTEXITCODE) { throw 'Activity test build failed' }
& $testExe
if ($LASTEXITCODE) { throw 'Activity checks failed' }
