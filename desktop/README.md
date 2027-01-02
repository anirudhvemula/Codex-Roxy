# Roxy on macOS and Linux

Choose **arm64** for Apple silicon or 64-bit ARM Linux, **x64** for Intel Macs and Intel or AMD Linux. The packages include Python and Qt. Install the Codex CLI separately and sign in with your ChatGPT account for live usage.

## Settle in

- **macOS** — Open the DMG, drag Roxy to Applications, then open the installed app. The app has an ad-hoc signature and is not Apple notarized. Gatekeeper may block it. Verify the release checksum and source before deciding whether to allow it in System Settings → Privacy & Security.
- **Linux** — Extract the tar.gz into a permanent folder and run `./Roxy/Roxy`. Keep the entire folder together. Target Ubuntu 22.04+ on x64 or Ubuntu 24.04+ on ARM64, with an X11 desktop or XWayland. On Ubuntu, install missing desktop dependencies with `sudo apt install libxcb-shape0 libxcb-cursor0 libxkbcommon-x11-0 libxcb-icccm4 libxcb-keysyms1 libxcb-image0 libxcb-render-util0 libxcb-xinerama0 libegl1 libgl1 libxss1`. Sound uses paplay, pw-play or aplay when available. If Wayland restricts positioning, try an X11 session.

Roxy looks for the Codex executable in the macOS app bundle, PATH and common installation folders. If needed, set **ROXY_CODEX_EXE** to the absolute path in the environment that launches Roxy. GUI launchers may have a different PATH from your shell. Roxy calls the local Codex app server for account limits about once per minute. He never asks for your password or API key.

Drag Roxy to move him. Right-click the widget or use the tray or menu bar for settings, including **Start at login**, **Mute all sounds**, reminders, jokes and activity mode. Click **Race Roxy** and type the sample. Esc exits. Roxy barks once when a usage window reaches 90%. Expired readings disappear until refreshed. Old data is marked stale if a refresh fails.

## Platform differences

Automatic animation uses status and timing from the local Codex thread history database under CODEX_HOME or ~/.codex. Roxy checks recent user turns, ignores nested reviews and stops treating hour-old records as active. This is a best-effort signal. It cannot see chat activity in a browser or a standalone ChatGPT window. Missing or incompatible history leaves Roxy standing by. Use **Activity → Working** or **Waiting** to override. Roxy does not query prompt or reply text.

Window placement, floating above other windows, and tray support depend on your desktop. Break reminders use the system idle timer on macOS and X11 and are inactive without it. No keystrokes are monitored outside the race widget. To uninstall, turn off login startup, quit Roxy and remove the app or extracted folder.

## Build and test

Use Python 3.12 from the repository root in a virtual environment.

```sh
python -m pip install -r desktop/requirements.txt
python -m unittest discover -s desktop -v
python desktop/roxy.py --self-test
python desktop/package.py
```

The build runs a second self-test from the packaged executable before writing to release/. No account is needed for the tests.

## Third-party software

The distribution uses dynamically loaded PySide6 Essentials, shiboken6 and Qt 6.9.3 under LGPLv3. The libraries can be replaced for debugging modifications. See bundled notices in assets, [Qt source](https://download.qt.io/archive/qt/6.9/6.9.3/single/), [Qt for Python source](https://code.qt.io/cgit/pyside/pyside-setup.git/tree/?h=v6.9.3) and [LGPLv3](https://www.gnu.org/licenses/lgpl-3.0.html). Python is distributed under the PSF license. PyInstaller uses its bootloader exception.
