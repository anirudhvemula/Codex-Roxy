# Codex-Roxy 🐾

<img src="assets/Typing.gif" alt="Roxy, a golden Labrador puppy in teal headphones, furiously typing on a laptop" width="160" align="right">

**Sit. Stay. Git fetch.**

I asked Codex to build me a dog who could fetch my remaining Codex allowance.

By the time he learned, there was considerably less to fetch.

Roxy turns up on your Mac, Linux or Windows desktop, tracks the **usage windows your Codex account reports**, and barks at **90%**. He also thinks he can outtype you. He has four paws and absolutely no respect for your résumé.

**[Download Roxy](https://github.com/anirudhvemula/Codex-Roxy/releases/latest)** · [Check SHA-256 hashes](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/SHA256SUMS.txt)

<br clear="right">

## Bring Roxy home

### macOS and Linux

One dog, four new builds. Still no plans to support the vacuum cleaner.

| Desktop | Download | Getting started |
| --- | --- | --- |
| macOS | [Apple silicon](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/Roxy-macOS-arm64.dmg) · [Intel](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/Roxy-macOS-x64.dmg) | Drag Roxy to Applications. The app is ad-hoc signed and has no Apple notarization. Gatekeeper may block it. |
| Linux | [x64](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/Roxy-Linux-x64.tar.gz) · [ARM64](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/Roxy-Linux-arm64.tar.gz) | Extract and run `./Roxy/Roxy`. Keep the folder together. Tested on Ubuntu 22.04 x64 and 24.04 ARM64 with X11. |

Sign in to the Codex CLI for live usage. Right-click Roxy for startup, sounds, break reminders and activity settings. **Auto** follows local Codex turn status where available. It can’t detect standalone ChatGPT or browser activity. Wayland may limit tray support and positioning. See the [Mac and Linux guide](desktop/README.md) for setup, dependencies, privacy and platform differences.

### Windows

The rest of this guide covers the Windows version.

You’ll need Windows 10 or 11 (x64), .NET Framework 4.8 or later, and the Microsoft Store version of the Codex desktop app. Open Codex and sign in first.

| Pick one | What happens |
| --- | --- |
| [Windows installer](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/Roxy-Setup-x64.msi) | Adds Roxy to your Start menu. Choose whether he starts at sign-in, then select **Show Roxy on the desktop** on the last screen. |
| [Portable Roxy.exe](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/Roxy.exe) | Save it and double-click. No installation or startup shortcut. Ideal for fostering. |

The installer asks a running installed copy to quit before updating it. Quit portable copies and older versions manually first. Both downloads are unsigned, so Windows may show an unknown publisher warning. You can check either file against [SHA256SUMS.txt](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/SHA256SUMS.txt).

#### Upgrading Roxy on Windows

Use the same installation method you started with. Your saved position, sound settings and reminders live outside the executable.

- **Windows installer** — Run the [latest MSI](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/Roxy-Setup-x64.msi) and keep your preferred sign-in option.
- **Portable EXE** — Quit Roxy from the tray, replace the old EXE with the [latest download](https://github.com/anirudhvemula/Codex-Roxy/releases/latest/download/Roxy.exe), then open it.
- **PowerShell installation** — Quit Roxy and replace `%LOCALAPPDATA%\Programs\Codex-Roxy\Roxy.exe` with the latest EXE. Open it again. An existing startup shortcut will still work.

**Where did the dog go?** Roxy opens at his saved spot, or near the bottom right on first launch. He keeps a tray icon near the clock and stays off the taskbar. Click the tray icon to hide or show him. Launching the EXE again brings him back without creating a second dog.

## Throw a prompt. He’ll fetch.

![Roxy waiting, fetching a prompt, coding and napping when the limit runs out](assets/Moods.png)

* **Waiting for you** — Roxy puts the laptop away. After about 12 seconds of waiting while you’re active he fetches a tiny terminal tennis ball. “I know fetch. You know prompts. Team up?” Hover to give him a pet. He’ll wait at least three minutes between invitations, and repeats only while you’re active. Uncheck **Prompt nudges** in the tray for quiet company.
* **ChatGPT working** — Back to the laptop, with his usual short breaks. A new response clears his invitation even if he’s mid-fetch.
* **Approval needed** — If Roxy recognizes a pair of approval and rejection buttons, he calls you over. You make the decision in ChatGPT.
* **Out of prompts** — Roxy gives you the sad eyes and gets under his blanket when Codex reports a block. He accounts for available credits and explicit spend restrictions. A reset timer triggers a fresh check. If permission information is missing, a full meter can put him to sleep, but the clock alone won’t wake him. Break reminders and local typing races still work.
* **Giving a presentation?** Turn on **Hide in full screen** in the tray menu. Roxy hides during a detected presentation or full-screen app and comes back when it ends. You can still hide him manually.

Right-click the tray icon to see his current state. While the widget is visible and has capacity, Roxy checks the Windows ChatGPT or Codex desktop app about once a second via Windows UI Automation. He looks for the prompt control and buttons such as **Stop**, **Send** and **Dictate**. If a dialog hides those controls, he checks for a live task indicator such as **Thinking** or **Running command** in the thread.

Roxy doesn’t read drafts, chat messages or browser tabs. Background threads, other languages and app layout changes can affect detection. If he can’t identify either signal, he stands by without typing or nudging.

## Mandatory walk breaks

Roxy still takes walks, tilts his head, jumps, waves, looks around the room and bobs to his headphones. His walks stay on the current monitor. The meters stay put, and you can click through him while he walks.

Right-click his tray icon and choose **Take a break** to try the tricks yourself. **Race Roxy** brings him back to the keyboard immediately. Hiding the widget pauses the animations. The tray menu still has the usage meters, reset timers, sound controls and **Quit Roxy**.

![Roxy sipping coffee, napping, asking for pets and getting back to work](assets/Breaks.png)

Roxy now has a coffee mug, a nap blanket and a performance review coming up. When he raises a paw with a **?**, hover over him to give him a pet. He’ll send back a heart.

### A tiny union rep for your desk

* **Break reminders** default to 50 active minutes. Choose 30, 50, 90 or Off from the tray. A short message suggests stretching or getting water. You can keep typing.
* **Occasional dog jokes** are on by default. Roxy waits 20–40 active minutes between jokes. A reminder restarts that wait. Turn them off in the tray or request one anytime under **Take a break → Tell a dog joke**.
* The clock pauses after a minute without input. Five minutes away or hiding the widget resets it. Messages wait until you’re back at work and out of a race. Roxy uses the Windows last-input time and keeps elapsed time in memory. He doesn’t collect key values, mouse positions or app names.

## Race a Labrador

Choose **Race Roxy** in the tray menu or click the button under his laptop. Type the highlighted line exactly, including spaces. Your first keystroke starts the clock. A typo flashes red so you can retry that character. Roxy types one character every 360 ms.

The race pauses if the panel loses focus. Click it to resume. The first to finish wins. Press **Enter** for a rematch or **Esc** to return to usage. The result screen returns to usage after ten seconds. Scores last until you quit. The race only handles input while its panel has focus. The snippets are local and never executed. Nobody is giving a Labrador shell access.

## The 90% bark

Roxy barks once when he first sees either reported window at or above 90% used. If both cross together, he barks once. He remembers the alert across restarts. When usage drops below 85%, he arms the next bark even if the previous reset time hasn’t arrived. High usage also turns the meter coral and adds a red dot to the tray icon.

| Tray control | What you hear |
| --- | --- |
| **Test bark** | One practice woof. The real alert stays armed. |
| **Bark only** | Usage alerts, without keyboard taps, toy squeaks or victory sounds. |
| **Mute all sounds** | Silence, even at 90%. The speaker in the widget toggles the same setting. |

With sound effects enabled, Roxy occasionally taps his keys or squeaks a toy every 5–12 minutes while the widget is visible outside a race. Beat him to hear the victory squeak. Muted alerts stay silent when you unmute.

## Tricks he knows

| Command | How to give it | What Roxy does |
| --- | --- | --- |
| **Fetch** | Click **↻** | Checks your Codex usage immediately. He also fetches it every minute and when a timer expires. |
| **Stay** | Drag him to a free corner | Remembers the spot across restarts. Unplug that monitor and he finds his way back to your primary display. |
| **Paw** | Hover over him | Waves. You can do this as often as you like. Unlimited paws. |
| **When?** | Hover over a meter | Shows the reset date and time in your time zone. The countdown ticks every second. |
| **Bedtime** | Click **×** or press **Esc** from usage | Hides the widget. Roxy keeps watch from the tray. |

**The bars show what’s left.** If a bar is nearly empty, this may be a good time to take the dog for a walk.

## Frequently barked questions

**Can he get me more Codex?**

He can fetch a limit. He can’t raise one. We’re working on “leave it.”

**Why does one meter show dashes?**

Roxy hides absent windows. For accounts with a single window he uses the spare space for his activity and available reset count when reported. Dashes mean a reading expired or is unavailable. If a refresh fails, Roxy marks the last reading as stale and retries automatically. Check that Codex is installed and signed in if he stays offline.

**Does he read my code?**

Roxy asks the installed Codex app server for `account/rateLimits/read` over standard input and output. Codex handles sign-in. Roxy uses the computer clock and the reset times Codex supplies. He keeps usage percentages in memory. Under `%LOCALAPPDATA%\Codex-Roxy`, he saves his location in `position.json` and his sound, reminder and joke preferences and alerted windows’ reset times in `sound.json`. He keeps the previous settings in `sound.json.bak`. When saving recovered preferences he preserves a damaged original separately. An unexpected managed error can leave a local `last-error.txt` containing the time, exception type and method name. He never reads your editor or records keystrokes outside the game.

**Is he actually watching me?**

He’s looking straight out of an [animation frame](assets/Roxy.gif). No camera, no screen capture, just excellent eye contact. The Windows widget uses the [original sprite sheet](assets/spritesheet.png) alongside the laptop frames and works independently of the ChatGPT pet.

## Build from source on Windows

Download and extract this repository, or clone it with Git. In PowerShell, from the repository folder, run

```powershell
.\install.ps1
Start-Process "$env:LOCALAPPDATA\Programs\Codex-Roxy\Roxy.exe"
```

For a Windows Installer installation, use the MSI to upgrade. If you use a standalone Codex CLI without the Store app, you can set `ROXY_CODEX_EXE` to the full path of a trusted `codex.exe` that supports the app server.

The script builds the app with the Windows .NET Framework compiler. It copies Roxy to your per-user Programs folder and adds a shortcut called **Codex-Roxy** to your Startup folder. To install without sign-in startup, run `.\install.ps1 -NoStartup`. To build a portable copy without installing it, run `.\build.ps1` and open `bin\Roxy.exe`.

To build the MSI and checksums, extract the [WiX 3.14.1 binaries](https://github.com/wixtoolset/wix3/releases/tag/wix3141rtm) and run `.\package.ps1 -WixBin 'C:\path\to\wix'` with the folder containing `candle.exe` and `light.exe`. The three release files are written to `bin`.

Run `.\tests\activities.ps1` to open a temporary muted widget and check the animations, walk routes, tray controls, idle time, reminders, jokes and race interruptions. The test uses a mock composer, synthetic account responses and temporary files. It runs without a Codex login.

### Check the live working-to-idle transition

With Roxy visible, open PowerShell in the repository folder. Start a prompt in ChatGPT or Codex that will take a little while to finish, then run

```powershell
$report = ".\roxy-idle-$(Get-Date -Format 'yyyyMMdd-HHmmss').log"
.\tests\live-idle.ps1 -Report $report -Seconds 240
Get-Content -LiteralPath $report
```

Keep the conversation open and let the response finish. The test checks the visible composer controls and Roxy’s status. It doesn’t save your prompts or replies.

- **PASS** means the same Roxy process matched the working state, then showed **Waiting for a prompt** for four consecutive samples while the composer was ready.
- **INCONCLUSIVE** means the test missed part of the transition. Check that both windows are visible, Roxy is out of race mode and your usage limit hasn’t put him to sleep. Try again during a longer response.


## Uninstall on Windows

Right-click the tray icon and choose **Quit Roxy** first.

- **MSI installation** — Uninstall **Codex-Roxy** from Windows Settings → Apps.
- **Portable** — Delete the downloaded executable.
- **PowerShell installation** — Open the Startup folder with `shell:startup` and remove **Codex-Roxy.lnk**. Delete the `Codex-Roxy` folder under `%LOCALAPPDATA%\Programs`.

To clear saved preferences, remove `position.json`, `sound.json`, any backups, damaged copies and the optional error log from `%LOCALAPPDATA%\Codex-Roxy`.

---

Found a bug? [Open an issue](https://github.com/anirudhvemula/Codex-Roxy/issues). Please describe what happened, what you expected, and whether anyone said “walk” immediately beforehand.
