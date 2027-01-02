import ctypes as ct
import os
from pathlib import Path
import plistlib
import shutil
import subprocess
import sys

from core import child_env

MAC = sys.platform == "darwin"
HOME = Path.home()
CONFIG = Path(os.getenv("XDG_CONFIG_HOME") or HOME / ".config")
STARTUP = (HOME / "Library/LaunchAgents/io.github.anirudhvemula.roxy.plist" if MAC else
           CONFIG / "autostart/codex-roxy.desktop")


def login(enable):
    if not enable:
        STARTUP.unlink(missing_ok=True)
        return
    exe = str(Path(sys.executable).resolve())
    if not getattr(sys, "frozen", False) or "/AppTranslocation/" in exe:
        raise ValueError("Install Roxy in a permanent location first.")
    if MAC:
        data = plistlib.dumps(dict(Label="io.github.anirudhvemula.roxy",
                                    ProgramArguments=[exe], RunAtLoad=True))
    else:
        if any(c in exe for c in "\n\r"):
            raise ValueError("Choose a folder without line breaks.")
        escaped = "".join("\\" + c if c in '"$\\\x60' else c for c in exe)
        escaped = escaped.replace("\\", "\\\\").replace("%", "%%")
        data = ('[Desktop Entry]\nType=Application\nName=Codex Roxy\n'
                f'Exec="{escaped}"\nTerminal=false\n').encode()
    STARTUP.parent.mkdir(exist_ok=True, parents=True)
    STARTUP.write_bytes(data)


def play(path):
    players = ["afplay"] if MAC else ["paplay", "pw-play", "aplay"]
    for name in players:
        player = shutil.which(name)
        if player:
            try:
                subprocess.run([player, str(path)], env=child_env(), timeout=5,
                               stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, check=True)
                return
            except (OSError, subprocess.SubprocessError):
                continue


def idle_seconds():
    try:
        if MAC:
            fn = ct.CDLL("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics"
                        ).CGEventSourceSecondsSinceLastEventType
            fn.argtypes = [ct.c_int, ct.c_uint32]
            fn.restype = ct.c_double
            return fn(1, 0xffffffff)
        if os.getenv("XDG_SESSION_TYPE") == "wayland" or not os.getenv("DISPLAY"):
            return None
        x = ct.CDLL("libX11.so.6")
        saver = ct.CDLL("libXss.so.1")
        x.XOpenDisplay.restype = ct.c_void_p
        x.XDefaultRootWindow.restype = ct.c_ulong
        display = ct.c_void_p(x.XOpenDisplay(None))
        if not display:
            return None
        try:
            class Info(ct.Structure):
                _fields_ = [("window", ct.c_ulong), ("state", ct.c_int), ("kind", ct.c_int),
                            ("since", ct.c_ulong), ("idle", ct.c_ulong), ("mask", ct.c_ulong)]
            info = Info()
            root = ct.c_ulong(x.XDefaultRootWindow(display))
            if saver.XScreenSaverQueryInfo(display, root, ct.byref(info)):
                return info.idle / 1000
        finally:
            x.XCloseDisplay(display)
    except (OSError, AttributeError):
        pass
    return None
