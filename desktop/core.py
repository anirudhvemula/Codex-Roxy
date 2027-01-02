"""Local Codex transport and usage state. No desktop dependencies."""
import json
import math
import os
from pathlib import Path
import shutil
import sqlite3
import subprocess
import threading
import time
from contextlib import closing
from dataclasses import dataclass

VERSION = "1.8.0"


def child_env():
    env = os.environ.copy()
    # Do not inject PyInstaller's libraries into the system CLI or audio player.
    if "LD_LIBRARY_PATH_ORIG" in env:
        env["LD_LIBRARY_PATH"] = env.pop("LD_LIBRARY_PATH_ORIG")
    elif "_PYI_APPLICATION_HOME_DIR" in env:
        env.pop("LD_LIBRARY_PATH", None)
    return env


def codex():
    override = os.getenv("ROXY_CODEX_EXE")
    home = Path.home()
    roots = [Path("/Applications"), home / "Applications"]
    paths = [root / (name + ".app/Contents/Resources/codex")
             for root in roots for name in ("Codex", "ChatGPT")]
    paths += [shutil.which("codex"), "/opt/homebrew/bin/codex", "/usr/local/bin/codex",
              home / ".local/bin/codex", home / ".npm-global/bin/codex", "/snap/bin/codex"]
    for path in ([override] if override else paths):
        if path and Path(path).is_absolute() and Path(path).is_file() and os.access(path, os.X_OK):
            return str(path)
    raise FileNotFoundError("Codex CLI unavailable")


def read_usage():
    client = {"name": "roxy_usage", "title": "Roxy Usage", "version": VERSION}
    with subprocess.Popen([codex(), "app-server", "--stdio"], env=child_env(),
                          stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL,
                          text=True, encoding="utf-8", cwd=Path.home()) as process:
        def send(**message):
            process.stdin.write(json.dumps(message) + "\n")
            process.stdin.flush()

        def request(seq, method, params):
            send(id=seq, method=method, params=params)
            for line in process.stdout:
                reply = json.loads(line)
                if reply.get("id") == seq:
                    if not isinstance(reply.get("result"), dict):
                        raise ValueError("Codex request failed")
                    return reply["result"]
            raise OSError("Codex disconnected")

        timeout = threading.Timer(20, process.kill)
        timeout.start()
        try:
            request(1, "initialize", {"clientInfo": client})
            send(method="initialized")
            return request(2, "account/rateLimits/read", {})
        finally:
            timeout.cancel()
            if process.poll() is None:
                process.terminate()
            try:
                process.wait(timeout=2)
            except subprocess.TimeoutExpired:
                process.kill()


def activity(home=None, now=None):
    """Read status and timing only. Ignore abandoned turns and nested reviews."""
    base = Path(home or os.getenv("CODEX_HOME") or Path.home() / ".codex").expanduser()
    db = base / "thread_history_1.sqlite"
    if not db.is_file():
        return "unknown"
    now = int(now or time.time())
    try:
        with closing(sqlite3.connect(db.resolve().as_uri() + "?mode=ro", uri=True,
                                     timeout=0.15)) as conn:
            rows = conn.execute(
                "SELECT status, started_at FROM thread_turns WHERE first_user_item_id IS NOT NULL "
                "AND (root_turn_id IS NULL OR root_turn_id = turn_id) "
                "AND started_at BETWEEN ? AND ?", (now - 3600, now + 5)).fetchall()
            if rows or conn.execute("SELECT 1 FROM thread_turns LIMIT 1").fetchone():
                return "working" if any(s == "inProgress" for s, _ in rows) else "waiting"
    except (OSError, sqlite3.Error, RuntimeError, ValueError):
        pass
    return "unknown"


def countdown(seconds):
    if seconds is None:
        return "Reset unknown"
    if seconds <= 0:
        return "Refreshing…"
    days, sec = divmod(int(seconds), 86400)
    hours, sec = divmod(sec, 3600)
    minutes, sec = divmod(sec, 60)
    return (f"{days}d " if days else "") + f"{hours:02}:{minutes:02}:{sec:02}"


@dataclass(frozen=True)
class Window:
    mins: int
    used: float
    reset: int | None

    @property
    def label(self):
        n = self.mins
        if not n:
            return "Usage"
        if abs(n - 300) <= 15:
            return "5-hour"
        if abs(n - 10080) <= 504:
            return "Weekly"
        if 40320 <= n <= 44640:
            return "Monthly"
        if n % 1440 == 0:
            return f"{n//1440} days"
        return f"{n//60} hr" if n % 60 == 0 else f"{n} min"

    def expired(self, now):
        return self.reset is not None and self.reset <= now


def parse(result, now, asleep=False):
    selected = (result.get("rateLimitsByLimitId") or {}).get("codex") or result.get("rateLimits")
    if not isinstance(selected, dict):
        raise ValueError("No Codex limits")
    windows = []
    for name in ("primary", "secondary"):
        item = selected.get(name) or {}
        used = item.get("usedPercent")
        if isinstance(used, bool) or not isinstance(used, (float, int)) or not math.isfinite(used) or used < 0:
            continue
        reset = item.get("resetsAt")
        windows.append(Window(int(item.get("windowDurationMins") or 0),
                              math.floor(min(100, used) * 10) / 10,
                              int(reset) if reset is not None else None))
    windows.sort(key=lambda w: w.mins)
    credits = selected.get("credits") or {}
    extra = credits.get("hasCredits") or credits.get("unlimited")
    blocked = selected.get("spendControlReached") or selected.get("rateLimitReachedType")
    allowed = result.get("ordinaryUsageAllowed")
    spent = any(w.used >= 100 and not w.expired(now) for w in windows)
    sleep = bool(blocked or (not extra and (asleep or spent if allowed is None else not allowed)))
    return windows, sleep


def alerts(windows, now, previous):
    """Keep alert latches through restarts, rounding changes and transient read failures."""
    state = dict(previous)
    bark = False
    for index, w in enumerate(windows):
        if w.expired(now):
            continue
        key = str(w.mins or index)
        until = state.get(key)
        if w.used < 85 or (until and until <= now):
            state.pop(key, None)
        if w.used >= 90:
            bark |= key not in state
            state[key] = w.reset
    return state, bark
