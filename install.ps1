param([switch]$NoStartup)

$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'build.ps1')
$binary = Join-Path $PSScriptRoot 'bin\Roxy.exe'
$installDir = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\Codex-Roxy'
$app = Join-Path $installDir 'Roxy.exe'
if (Get-ItemProperty -Path 'HKCU:\Software\Codex-Roxy' -Name App -ErrorAction SilentlyContinue) {
    throw 'Roxy is managed by Windows Installer. Use the MSI to upgrade or uninstall that copy first.'
}
$startupDir = [Environment]::GetFolderPath('Startup')
$linkPath = Join-Path $startupDir 'Codex-Roxy.lnk'
$shell = New-Object -ComObject WScript.Shell
if ((Test-Path -LiteralPath $linkPath) -and ($shell.CreateShortcut($linkPath).TargetPath -ne $app)) {
    throw 'Another app owns the Codex-Roxy startup shortcut.'
}
New-Item -ItemType Directory -Path $installDir -Force | Out-Null
foreach ($instance in (Get-Process -Name Roxy -ErrorAction SilentlyContinue)) {
    if ($instance.Path -eq $app) {
        if ([version]$instance.MainModule.FileVersionInfo.FileVersion -ge [version]'1.3.0.0') {
            Start-Process -FilePath $binary -ArgumentList '--quit' -WindowStyle Hidden -Wait
        } else {
            throw 'Please quit the legacy version from its menu before upgrading.'
        }
        if (!$instance.WaitForExit(5000)) {
            throw 'Choose Quit Roxy from the tray menu, then retry.'
        }
    }
}
Copy-Item -LiteralPath $binary -Destination $app -Force
if ((Get-FileHash -LiteralPath $app).Hash -ne (Get-FileHash -LiteralPath $binary).Hash) {
    throw 'The installed executable does not match the build.'
}
if ($NoStartup) {
    if (Test-Path -LiteralPath $linkPath) { Remove-Item -LiteralPath $linkPath }
    Write-Output "Installed $app without automatic startup."
} else {
    $shortcut = $shell.CreateShortcut($linkPath)
    $shortcut.TargetPath = $app
    $shortcut.WorkingDirectory = $installDir
    $shortcut.Description = 'Show Roxy and Codex usage at sign-in'
    $shortcut.Save()
    if ($shell.CreateShortcut($linkPath).TargetPath -ne $app) { throw 'Startup shortcut verification failed.' }
    Write-Output "Installed $app and verified $linkPath"
}
