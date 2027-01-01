# Codex-Roxy 🐾

<img src="assets/Roxy.gif" alt="Roxy, a golden Labrador puppy in teal headphones, waving a paw" width="160" align="right">

**Sit. Stay. Fetch my rate limits.**

I asked Codex to build me a dog who could fetch my remaining Codex allowance.

By the time he learned, there was considerably less to fetch.

Roxy is a little Windows desktop companion who keeps your **five-hour and weekly Codex usage** in sight. He shows how much you’ve used, how much you have left, and exactly how long until each limit resets.

**[Download the Windows installer](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/Roxy-Setup-x64.msi)** · [Get the portable EXE](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/Roxy.exe) · [View releases and checksums](https://github.com/anirudhvemula/Codex-Roxy/releases/latest)

<br clear="right">

## Bring Roxy home

You’ll need Windows 10 or 11 (x64), .NET Framework 4.8 or later, and the Microsoft Store version of the Codex desktop app. Open Codex and sign in first.

| Pick one | What happens |
| --- | --- |
| [Windows installer](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/Roxy-Setup-x64.msi) | Adds Roxy to your Start menu. Choose whether he starts at sign-in, then select **Open Roxy** on the last screen. |
| [Portable Roxy.exe](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/Roxy.exe) | Save it and double-click. No installation or startup shortcut. Ideal for fostering. |

Close any running copy before updating. Both downloads are unsigned, so Windows may show an unknown publisher warning. You can check either file against [SHA256SUMS.txt](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/SHA256SUMS.txt).

## Tricks he knows

| Command | How to give it | What Roxy does |
| --- | --- | --- |
| **Fetch** | Click **↻** | Checks your Codex usage immediately. He also fetches it every minute and when a timer expires. |
| **Stay** | Drag him to a free corner | Remembers the spot across restarts. Unplug that monitor and he finds his way back to your primary display. |
| **Paw** | Hover over him | Waves. You can do this as often as you like. Unlimited paws. |
| **When?** | Hover over a meter | Shows the reset date and time in your time zone. The countdown ticks every second. |
| **Bedtime** | Click **×** or press **Esc** | Closes the widget for this session. |

**The bars show what’s left.** If a bar is nearly empty, this may be a good time to take the dog for a walk.

## Frequently barked questions

**Can he get me more Codex?**

He can fetch a limit. He can’t raise one. We’re working on “leave it.”

**Why does one meter show dashes?**

Roxy only shows the limits Codex reports for your account. If a window is missing, dashes mean the reading is unavailable. If a refresh fails, Roxy marks the last reading as stale and retries automatically. Check that Codex is installed and signed in if he stays offline.

**Does he read my code?**

Roxy asks the installed Codex app server for `account/rateLimits/read` over standard input and output. Codex handles sign-in. During normal use, Roxy keeps readings in memory and saves his desktop position in `%LOCALAPPDATA%\Codex-Roxy\position.json`. He uses your computer’s clock and the reset times Codex supplies.

**Does he do all the tricks in the GIF?**

The Windows widget uses ten frames to idle and wave. The [full sprite sheet](assets/spritesheet.png) includes the extra animations and gaze directions for the ChatGPT pet. The widget works independently, so you can keep your current pet. Roxy is happy to share the couch.

## Build from source

Download and extract this repository, or clone it with Git. In PowerShell, from the repository folder, run

```powershell
.\install.ps1
Start-Process "$env:LOCALAPPDATA\Programs\Codex-Roxy\Roxy.exe"
```

The script builds the app with the Windows .NET Framework compiler. It copies Roxy to your per-user Programs folder and adds a shortcut called **Codex-Roxy** to your Startup folder. To install without sign-in startup, run `.\install.ps1 -NoStartup`. To build a portable copy without installing it, run `.\build.ps1` and open `bin\Roxy.exe`.

To build the MSI and checksums, extract the [WiX 3.14.1 binaries](https://github.com/wixtoolset/wix3/releases/tag/wix3141rtm) and run `.\package.ps1 -WixBin 'C:\path\to\wix'` with the folder containing `candle.exe` and `light.exe`. The three release files are written to `bin`.

## Uninstall

Close Roxy first.

- **MSI installation** — Uninstall **Codex-Roxy** from Windows Settings → Apps.
- **Portable** — Delete the downloaded executable.
- **PowerShell installation** — Open the Startup folder with `shell:startup` and remove **Codex-Roxy.lnk**. Delete the `Codex-Roxy` folder under `%LOCALAPPDATA%\Programs`.

To clear the saved position, remove `%LOCALAPPDATA%\Codex-Roxy\position.json`.

---

Found a bug? [Open an issue](https://github.com/anirudhvemula/Codex-Roxy/issues). Please describe what happened, what you expected, and whether anyone said “walk” immediately beforehand.
