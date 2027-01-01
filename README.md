# Codex-Roxy

<img src="assets/Roxy.gif" alt="Roxy, a golden Labrador puppy wearing teal headphones" width="144" align="right">

Roxy is a small, always-on-top Windows widget that shows your Codex usage. He waves when you hover over him and remembers where you drag him.

Each meter shows the percentage used, the percentage left, and the time until reset. The bars represent the remaining allowance. Hover over a meter for the exact reset time in your local time zone.

## Download for Windows

Use 64-bit Windows 10 or 11 with .NET Framework 4.8 and the Microsoft Store version of the Codex desktop app. Open Codex and sign in before first use.

- **[Windows installer](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/Roxy-Setup-x64.msi)** — Install for your Windows account, add a Start menu shortcut, and choose whether to start Roxy at sign-in. Select **Open Roxy** on the last screen to launch him.
- **[Portable Roxy.exe](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/Roxy.exe)** — Save the file anywhere and double-click it. You can use the portable version without adding a startup shortcut.

Choose one download. Close any running copy before updating. Both files are unsigned, so Windows may show an unknown publisher warning. The [release page](https://github.com/anirudhvemula/Codex-Roxy/releases/latest) includes SHA-256 checksums.

## Build from source

Download and extract this repository, or clone it with Git. In PowerShell, from the repository folder, run

```powershell
.\install.ps1
Start-Process "$env:LOCALAPPDATA\Programs\Codex-Roxy\Roxy.exe"
```

The script builds the app with the Windows .NET Framework compiler. It copies Roxy to your per-user Programs folder and adds a shortcut called **Codex-Roxy** to your Startup folder. To install without sign-in startup, run `.\install.ps1 -NoStartup`. To build a portable copy without installing it, run `.\build.ps1` and open `bin\Roxy.exe`.

To build the MSI and checksums, extract the [WiX 3.14.1 binaries](https://github.com/wixtoolset/wix3/releases/tag/wix3141rtm) and run `.\package.ps1 -WixBin 'C:\path\to\wix'` with the folder containing `candle.exe` and `light.exe`. The three release files are written to `bin`.

## Using Roxy

- Drag Roxy to move him. He saves the monitor and position after you release the mouse. If that monitor is missing at startup, he appears on the primary display.
- Hover over Roxy to wave. Use **↻** to refresh immediately and **×** or **Esc** to quit for the session.
- The countdown updates every second. Usage refreshes once a minute and when a timer expires. Only windows reported by Codex have values. A missing window shows dashes. A failed refresh marks the previous reading as stale.
- If Roxy is offline, check that Codex is installed and signed in. Roxy retries automatically.

## Data and artwork

Roxy calls `account/rateLimits/read` through the installed Codex app server over standard input and output. Codex handles account authentication. Roxy keeps normal usage readings in memory and stores only window placement in `%LOCALAPPDATA%\Codex-Roxy\position.json`. The widget uses the local computer clock and the reset timestamps returned by Codex.

The ten embedded PNGs provide the idle and waving animations. [The full transparent sprite sheet](assets/spritesheet.png) includes the extra animations and gaze directions for the companion pet. The widget works independently of the selected pet in ChatGPT.

## Remove

Close Roxy first.

- **MSI installation** — Uninstall **Codex-Roxy** from Windows Settings → Apps.
- **Portable** — Delete the downloaded executable.
- **PowerShell installation** — Open the Startup folder with `shell:startup` and remove **Codex-Roxy.lnk**. Delete the `Codex-Roxy` folder under `%LOCALAPPDATA%\Programs`.

To clear the saved position, remove `%LOCALAPPDATA%\Codex-Roxy\position.json`.
