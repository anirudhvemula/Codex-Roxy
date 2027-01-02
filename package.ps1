param([Parameter(Mandatory=$true)][string]$WixBin)
$ErrorActionPreference = 'Stop'
$tools = (Resolve-Path -LiteralPath $WixBin).Path
Push-Location -LiteralPath $PSScriptRoot
try {
    & .\build.ps1
    $version = (Get-Item bin\Roxy.exe).VersionInfo.ProductVersion
    & "$tools\candle.exe" "-dRoxyVersion=$version" -nologo -arch x64 -out bin\Roxy.wixobj installer\Roxy.wxs
    if ($LASTEXITCODE) { throw 'WiX compilation failed.' }
    & "$tools\light.exe" -nologo -ext "$tools\WixUIExtension.dll" -cultures:en-us -spdb -out bin\Roxy-Setup-x64.msi bin\Roxy.wixobj
    if ($LASTEXITCODE) { throw 'MSI linking or validation failed.' }
    $lines = foreach ($name in @('Roxy.exe','Roxy-Setup-x64.msi')) {
        (Get-FileHash -Algorithm SHA256 -LiteralPath "bin\$name").Hash.ToLowerInvariant() + '  ' + $name
    }
    $lines | Set-Content -Encoding ascii -LiteralPath bin\SHA256SUMS.txt
    $lines
} finally {
    Pop-Location
}
