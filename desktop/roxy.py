"""Codex Roxy for macOS and Linux."""
import json
import math
import random
import sys
import threading
import time
from pathlib import Path

from PySide6.QtCore import (QLockFile, QPoint, QRect, QSettings, QStandardPaths, Qt,
                            QTimer, Signal)
from PySide6.QtGui import QColor, QFont, QIcon, QPainter, QPixmap
from PySide6.QtWidgets import QApplication, QMenu, QSystemTrayIcon, QWidget

import core
import integration as os_ui

ASSETS = Path(getattr(sys, "_MEIPASS", Path(__file__).resolve().parents[1])) / "assets"
INVITES = ["One tiny prompt? I brought my own cursor.", "You say fetch. I hear git fetch.",
           "My paws are free. Got a bug I can sniff out?", "Throw a prompt! I’ll bring most of it back."]
JOKES = ["My favorite part of Git? The branches.", "I fixed the bug. It was a flea.",
         "My code passed the sniff test. CI disagrees.", "I only work on the main bark."]
RACES = ["git fetch origin", "print('good boy')", "while paws: type()", "return more_treats"]
CENTER = Qt.AlignmentFlag.AlignCenter
WHITE = "#f3f7fc"
MINT = "#68e1ca"
GOLD = "#ffd181"
DIM = "#afc2d7"


def background(fn, *args):
    threading.Thread(target=fn, args=args, daemon=True).start()


class Roxy(QWidget):
    received = Signal(object)
    detected = Signal(str)

    def __init__(self, settings, test=False):
        super().__init__(None, Qt.WindowType.Tool | Qt.WindowType.FramelessWindowHint |
                         Qt.WindowType.WindowStaysOnTopHint)
        self.setWindowTitle("Codex Roxy")
        self.setAttribute(Qt.WidgetAttribute.WA_TranslucentBackground)
        if os_ui.MAC:
            self.setAttribute(Qt.WidgetAttribute.WA_MacAlwaysShowToolWindow)
        self.setFixedSize(264, 314)
        self.setMouseTracking(True)
        self.cfg = settings
        self.test = test
        self.sheet = QPixmap(str(ASSETS / "spritesheet.png"))
        self.laptop = [QPixmap(str(ASSETS / f"type{i}.png")) for i in range(6)]
        if self.sheet.width() != 1536 or self.sheet.height() < 1872 or any(p.isNull() for p in self.laptop):
            raise RuntimeError("Roxy artwork missing")
        self.icon = QIcon(self.sheet.copy(0, 0, 192, 208))
        self.setWindowIcon(self.icon)
        self.tray = QSystemTrayIcon(self.icon, self)
        self.menu = QMenu(self)
        self.menu.aboutToShow.connect(self.build_menu)
        self.tray.setContextMenu(self.menu)
        self.tray.activated.connect(self.activate)
        self.windows = []
        self.asleep = self.fetching = self.probing = False
        self.mode = self.cfg.value("mode", "auto")
        self.state = "unknown"
        self.error = "Fetching Codex usage…"
        self.race = self.typed = self.line = self.trick = ""
        self.start = self.until = self.speaking = self.wave = self.frame = 0
        self.drag = None
        self.active = 0
        self.breaks = self.cfg.value("breaks", 50, type=int)
        self.last_check = time.monotonic()
        self.invite = self.last_check + 12
        self.next_trick = self.last_check + 18
        self.refresh_at = self.last_check
        self.received.connect(self.accept)
        self.detected.connect(self.set_state)
        self.restore()
        if not test:
            self.build_menu()
            self.tray.show()
            self.animate = QTimer(self, interval=125)
            self.animate.timeout.connect(self.tick)
            self.animate.start()
            self.poll = QTimer(self, interval=2000)
            self.poll.timeout.connect(self.check)
            self.poll.start()
            self.check()

    def restore(self):
        area = QApplication.primaryScreen().availableGeometry()
        point = self.cfg.value("position", area.bottomRight() - QPoint(290, 345))
        screen = QApplication.screenAt(point + self.rect().center())
        if screen:
            area = screen.availableGeometry()
        self.move(max(area.left(), min(point.x(), area.right() - self.width() + 1)),
                  max(area.top(), min(point.y(), area.bottom() - self.height() + 1)))

    def flag(self, key):
        return self.cfg.value(key, key != "mute", type=bool)

    def build_menu(self):
        self.menu.clear()
        def choice(text, checked, fn):
            action = self.menu.addAction(text)
            action.setCheckable(True)
            action.setChecked(checked)
            action.triggered.connect(fn)

        self.menu.addAction(f"Roxy {core.VERSION}  ·  {self.mood()}").setEnabled(False)
        if self.tray.isSystemTrayAvailable():
            self.menu.addAction("Hide" if self.isVisible() else "Show Roxy", self.toggle)
        self.menu.addAction("Refresh usage", self.refresh)
        self.menu.addAction("End race" if self.race else "Race Roxy", self.competition)
        self.menu.addSeparator()
        for key, name in [("mute", "Mute all sounds"), ("effects", "Occasional sound effects"),
                          ("nudges", "Prompt reminders"), ("jokes", "Dog jokes")]:
            choice(name, self.flag(key), lambda value, k=key: self.cfg.setValue(k, value))
        choice("Start at login", os_ui.STARTUP.exists(), self.login)
        modes = self.menu.addMenu("Activity")
        for mode in ("auto", "working", "waiting"):
            a = modes.addAction(("✓  " if mode == self.mode else "     ") + mode.title())
            a.triggered.connect(lambda _, m=mode: self.change_mode(m))
        breaks = self.menu.addMenu("Break reminders")
        for mins in (30, 50, 90, 0):
            label = f"{mins} minutes" if mins else "Off"
            a = breaks.addAction(("✓  " if mins == self.breaks else "     ") + label)
            a.triggered.connect(lambda _, n=mins: self.interval(n))
        self.menu.addSeparator()
        self.menu.addAction("Quit Roxy", QApplication.quit)

    def interval(self, mins):
        self.breaks = mins
        self.active = 0
        self.cfg.setValue("breaks", mins)

    def login(self, enabled):
        try:
            os_ui.login(enabled)
            self.say("Login preference saved!")
        except (OSError, ValueError):
            self.say("Move Roxy to a permanent folder and try again.")

    def toggle(self):
        if self.race:
            self.competition()
        self.setVisible(not self.isVisible())
        if self.isVisible():
            self.restore()
            self.raise_()

    def activate(self, reason):
        if reason == QSystemTrayIcon.ActivationReason.Trigger and not os_ui.MAC:
            self.toggle()

    def contextMenuEvent(self, event):
        self.menu.popup(event.globalPos())

    def sound(self, name):
        if self.test or self.flag("mute") or (name != "bark" and not self.flag("effects")):
            return
        background(os_ui.play, ASSETS / (name + ".wav"))

    def refresh(self):
        if not self.fetching and not self.test:
            self.fetching = True
            background(self.read)

    def read(self):
        try:
            result = core.read_usage()
        except FileNotFoundError:
            result = "Install the Codex CLI"
        except Exception:
            result = "Check Codex sign-in"
        self.received.emit(result)

    def accept(self, result):
        self.fetching = False
        now = int(time.time())
        self.refresh_at = time.monotonic() + 60
        try:
            if not isinstance(result, dict):
                raise ValueError()
            self.windows, self.asleep = core.parse(result, now, self.asleep)
        except (ValueError, TypeError, AttributeError, OverflowError):
            self.error = result if isinstance(result, str) else "Usage unavailable"
            return
        self.error = "" if self.windows else "No usage windows reported"
        try:
            previous = json.loads(self.cfg.value("alerts", "{}"))
            flags, bark = core.alerts(self.windows, now, previous)
        except (ValueError, TypeError, AttributeError):
            flags, bark = core.alerts(self.windows, now, {})
        self.cfg.setValue("alerts", json.dumps(flags))
        if bark:
            self.sound("bark")
        if self.asleep:
            self.trick = self.line = ""
        for w in self.windows:
            if w.reset and w.reset > now:
                self.refresh_at = min(self.refresh_at, time.monotonic() + w.reset - now + 1)

    def change_mode(self, mode):
        self.mode = mode
        self.cfg.setValue("mode", mode)
        self.set_state("unknown" if mode == "auto" else mode)
        self.check()

    def probe(self):
        self.detected.emit(core.activity())

    def set_state(self, value):
        self.probing = False
        value = value if self.mode == "auto" else self.mode
        if value != self.state:
            self.state = value
            self.line = self.trick = ""
            self.invite = time.monotonic() + 12

    def check(self):
        now = time.monotonic()
        if not self.isVisible() and not self.tray.isSystemTrayAvailable():
            self.toggle()
        if now >= self.refresh_at:
            self.refresh()
        if self.mode == "auto" and not self.probing:
            self.probing = True
            background(self.probe)
        elif self.mode != "auto":
            self.set_state(self.mode)
        if now - self.last_check >= 15:
            elapsed = now - self.last_check
            self.last_check = now
            idle = os_ui.idle_seconds() if self.breaks else None
            if idle is None or idle >= 120 or elapsed > 120:
                self.active = 0
            elif idle < 30:
                self.active += elapsed
            if self.breaks and self.active >= self.breaks * 60 and not self.race and self.isVisible():
                self.active = 0
                self.say("Time for a stretch! I’ll guard the keyboard.", 12)

    def say(self, text, duration=7):
        self.line = text
        self.speaking = time.monotonic() + duration

    def mood(self):
        if self.race:
            return "Racing you"
        if self.asleep:
            return "Napping until reset"
        return {"waiting": "Waiting for a prompt", "working": "Coding with you"}.get(
            self.state, "Standing by")

    def tick(self):
        self.frame += 1
        now = time.monotonic()
        if self.frame % 8 == 0:
            tip = [self.mood()] + [f"{w.label} · {100-w.used:g}% left" for w in self.windows
                                   if not w.expired(time.time())]
            self.tray.setToolTip("\n".join(tip))
        if not self.isVisible():
            return
        if now >= self.speaking:
            self.line = ""
        if now >= self.until:
            self.trick = ""
        if self.race:
            if self.start and self.opponent() == len(self.race):
                self.finish("Roxy wins by a whisker!")
        elif not self.asleep and not self.line:
            if self.state == "waiting" and now >= self.invite and self.flag("nudges"):
                self.say(random.choice(INVITES))
                self.trick, self.until = "fetch", now + 7
                self.invite = now + random.randint(180, 300)
            elif now >= self.next_trick:
                self.trick = random.choice(["walk", "coffee", "nap", "look", "heart", "dance"])
                self.until = now + (9 if self.trick == "nap" else 4)
                self.next_trick = now + random.randint(32, 70)
                if self.flag("jokes") and random.random() < 0.15:
                    self.say(random.choice(JOKES))
                if random.random() < 0.22:
                    self.sound("keys" if self.state == "working" else "toy")
        self.update()

    def competition(self):
        self.race = "" if self.race else random.choice(RACES)
        self.start = 0
        self.typed = self.trick = self.line = ""
        if self.race:
            self.show()
            self.raise_()
            self.activateWindow()
            self.setFocus()

    def opponent(self):
        return min(len(self.race), int((time.monotonic() - self.start) / 0.36)) if self.start else 0

    def finish(self, message):
        self.race = ""
        self.say(message)
        self.sound("toy")

    def keyPressEvent(self, event):
        if not self.race:
            return
        if event.key() == Qt.Key.Key_Escape:
            self.race = ""
        elif event.text() and event.text() == self.race[len(self.typed)]:
            if self.opponent() == len(self.race):
                self.finish("Roxy wins by a whisker!")
                return
            self.start = self.start or time.monotonic()
            self.typed += event.text()
            if self.race == self.typed:
                self.finish("You win! Best two out of three?")

    def enterEvent(self, event):
        self.wave = time.monotonic() + 1.5

    def mousePressEvent(self, event):
        if event.button() == Qt.MouseButton.LeftButton:
            if event.position().y() > 280:
                self.competition()
            else:
                self.drag = event.globalPosition().toPoint() - self.pos()

    def mouseMoveEvent(self, event):
        if self.drag is not None:
            self.move(event.globalPosition().toPoint() - self.drag)

    def mouseReleaseEvent(self, event):
        if self.drag is not None:
            self.drag = None
            self.cfg.setValue("position", self.pos())
            self.restore()

    def paintEvent(self, event):
        p = QPainter(self)
        try:
            p.setRenderHints(QPainter.RenderHint.Antialiasing | QPainter.RenderHint.SmoothPixmapTransform)
            self.render_content(p)
        finally:
            p.end()

    def render_content(self, p):
        def box(x, y, width, height, radius, color):
            p.setPen(Qt.PenStyle.NoPen)
            p.setBrush(QColor(color))
            p.drawRoundedRect(x, y, width, height, radius, radius)

        def text(rect, string, color=WHITE, size=12, align=CENTER, bold=False):
            font = QFont()
            font.setPixelSize(size)
            font.setBold(bold)
            p.setFont(font)
            p.setPen(QColor(color))
            p.drawText(QRect(*rect), align, string)

        now = time.monotonic()
        f = self.frame
        move = "typing" if self.race else "nap" if self.asleep else (
            "wave" if now < self.wave else self.trick or
            ("typing" if self.state == "working" else "idle"))
        x, y = 74, 42
        if move == "typing":
            sprite = self.laptop[f % 6]
        else:
            if move == "walk":
                x += round(65 * math.sin(f / 5))
                row, idx = (1 if math.cos(f / 5) >= 0 else 2), f % 8
            elif move == "nap":
                row, idx = 0, 3
                y += round(2 * math.sin(f / 5))
            else:
                row, count = {"wave": (3, 4), "coffee": (6, 6), "look": (8, 6),
                              "fetch": (4, 5), "heart": (6, 6), "dance": (7, 6)}.get(move, (0, 6))
                idx = (f // 2) % count if row else (f % 38 if f % 38 < 6 else 0)
            sprite = self.sheet.copy(idx * 192, row * 208, 192, 208)
        p.drawPixmap(QRect(x, y, 116, 126), sprite)
        if move == "coffee":
            box(147, 133, 24, 15, 6, MINT)
            box(151, 136, 17, 9, 4, "#183246")
            box(127, 129, 32, 25, 6, MINT)
            box(130, 130, 26, 5, 2, "#67412b")
            text((125, 105 - f % 5, 32, 25), "∿∿", WHITE, 18)
        elif move == "nap":
            text((166, 62 - f % 12, 56, 30), "z Z", MINT, 20, bold=True)
        elif move == "heart":
            text((165, 58 - f % 8, 35, 30), "♥", "#ff839b", 23)
        elif move == "fetch":
            box(176, 129 - abs(4 - f % 8) * 4, 27, 27, 13, GOLD)
            text((176, 129 - abs(4 - f % 8) * 4, 27, 27), ">_", "#132332", 13, bold=True)
        if self.line:
            box(3, 1, 258, 44, 13, "#17283d")
            text((11, 2, 242, 42), self.line, align=int(CENTER) | int(Qt.TextFlag.TextWordWrap))
        box(2, 163, 260, 149, 18, "#142238")
        text((12, 169, 240, 22), self.mood(), MINT, 13, bold=True)
        if self.race:
            text((8, 192, 248, 28), self.race, WHITE, 17, bold=True)
            for i, (name, count) in enumerate([("You", len(self.typed)), ("Roxy", self.opponent())]):
                y = 222 + i * 25
                text((12, y, 52, 22), name)
                box(68, y+8, 174, 6, 3, "#344761")
                box(68, y+8, round(174*count/len(self.race)), 6, 3, [MINT, GOLD][i])
        else:
            for i, w in enumerate(self.windows):
                y = 193 + i * 43
                remaining = None if w.reset is None else w.reset - int(time.time())
                expired = w.expired(time.time())
                color = GOLD if w.used >= 90 else MINT
                label = "—" if expired else f"{w.used:g}% used  ·  {100-w.used:g}% left"
                text((14, y, 70, 19), w.label, WHITE, 12, Qt.AlignmentFlag.AlignVCenter, True)
                text((79, y, 170, 19), label, color, 12,
                     Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
                box(15, y+24, 119, 6, 3, "#344761")
                if not expired:
                    box(15, y+24, round(119*w.used/100), 6, 3, color)
                text((138, y+17, 111, 20), core.countdown(remaining), DIM, 11,
                     Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
            if not self.windows:
                text((10, 201, 244, 28), self.error, GOLD, 14)
                text((10, 228, 244, 24), "Right-click for options", DIM)
        box(13, 279, 238, 25, 10, "#243a54")
        footer = "Exit race  ·  Esc" if self.race else "Race Roxy  ›"
        if self.windows and self.error and not self.race:
            footer = "Stale data  ·  " + footer
        text((15, 280, 234, 22), footer, GOLD, 12, bold=True)


def main():
    app = QApplication(sys.argv)
    app.setQuitOnLastWindowClosed(False)
    app.setOrganizationName("Codex-Roxy")
    app.setApplicationName("Roxy")
    if "--self-test" in sys.argv:
        import tempfile
        with tempfile.TemporaryDirectory() as folder:
            cfg = QSettings(folder + "/test.ini", QSettings.Format.IniFormat)
            pet = Roxy(cfg, True)
            pet.show()
            app.processEvents()
            for name in ("bark", "keys", "toy"):
                assert (ASSETS / (name + ".wav")).read_bytes()[:4] == b"RIFF"
            pet.build_menu()
            assert core.VERSION in pet.menu.actions()[0].text()
            os_ui.idle_seconds()
            pet.set_state("working")
            pet.accept({"rateLimits": {"primary": {"usedPercent": 90, "windowDurationMins": 300},
                                       "secondary": {"usedPercent": 12, "windowDurationMins": 10080}}})
            assert pet.mood() == "Coding with you" and len(pet.windows) == 2
            typing = pet.grab().toImage()
            pet.set_state("waiting")
            assert pet.mood() == "Waiting for a prompt" and pet.grab().toImage() != typing
            for trick in ("coffee", "walk", "nap", "fetch", "heart", "dance", "look"):
                pet.trick = trick
                pet.say("A test prompt")
                assert not pet.grab().isNull()
            pet.accept({"rateLimits": {"primary": {"usedPercent": 100}}})
            assert pet.asleep
            pet.competition()
            assert pet.race and not pet.grab().isNull()
            pet.competition()
            assert pet.mood() == "Napping until reset"
            pet.accept({"rateLimits": {}, "ordinaryUsageAllowed": True})
            assert not pet.asleep
            pet.close()
            cfg.sync()
        print("Roxy", core.VERSION, "desktop self-test passed")
        return 0
    folder = Path(QStandardPaths.writableLocation(QStandardPaths.StandardLocation.AppLocalDataLocation))
    folder.mkdir(parents=True, exist_ok=True)
    lock = QLockFile(str(folder / "instance.lock"))
    lock.setStaleLockTime(0)
    if not lock.tryLock():
        return 0
    pet = Roxy(QSettings())
    pet.show()
    return app.exec()


if __name__ == "__main__":
    sys.exit(main())
