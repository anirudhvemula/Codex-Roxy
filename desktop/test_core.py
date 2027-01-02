import os
import sqlite3
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

import core


class Tests(unittest.TestCase):
    @unittest.skipIf(os.name == "nt", "Unix CLI fixture")
    def test_protocol(self):
        with tempfile.TemporaryDirectory() as tmp:
            cli = Path(tmp) / "mock codex"
            cli.write_text("""#!/usr/bin/env python3
import sys,json
assert sys.argv[1:] == ['app-server', '--stdio']
for method in ['initialize', 'initialized', 'account/rateLimits/read']:
    msg=json.loads(input())
    assert msg['method']==method
    if 'id' in msg:
        print('{"method":"notification"}')
        print(json.dumps(dict(id=msg['id'],result=dict(rateLimits={}))),flush=True)
""")
            cli.chmod(0o755)
            with patch.dict(os.environ, ROXY_CODEX_EXE=str(cli)):
                self.assertEqual(core.read_usage(), {"rateLimits": {}})

    def test_timers(self):
        self.assertEqual(core.countdown(90061), "1d 01:01:01")
        self.assertEqual(core.countdown(299), "00:04:59")
        self.assertEqual(core.countdown(0), "Refreshing…")
        self.assertEqual(core.countdown(None), "Reset unknown")

    def test_limits(self):
        data = {"rateLimitsByLimitId": {"codex": {
            "primary": {"usedPercent": 87, "windowDurationMins": 10080},
            "secondary": {"usedPercent": 99.99, "windowDurationMins": 300}}},
            "rateLimits": {"primary": {"usedPercent": 100}}}
        windows, sleep = core.parse(data, 100)
        self.assertEqual([w.label for w in windows], ["5-hour", "Weekly"])
        self.assertEqual(windows[0].used, 99.9)
        self.assertFalse(sleep)
        with self.assertRaises(ValueError):
            core.parse({}, 100)

    def test_exhaustion(self):
        limit = {"primary": {"usedPercent": 100, "resetsAt": 999}}
        data = {"rateLimits": limit}
        self.assertTrue(core.parse(data, 800)[1])
        self.assertFalse(core.parse(data, 999)[1])
        self.assertTrue(core.parse(data, 999, True)[1])
        data["ordinaryUsageAllowed"] = True
        self.assertFalse(core.parse(data, 800, True)[1])
        limit["spendControlReached"] = True
        self.assertTrue(core.parse(data, 800)[1])
        limit["spendControlReached"] = False
        data["ordinaryUsageAllowed"] = False
        limit["credits"] = {"hasCredits": True}
        self.assertFalse(core.parse(data, 800)[1])

    def test_alerts(self):
        def tick(used, now, prev):
            return core.alerts([core.Window(300, used, 200 if now < 200 else 400)], now, prev)
        state, bark = tick(90, 105, {})
        self.assertTrue(bark)
        self.assertFalse(tick(91, 109, state)[1])
        self.assertFalse(tick(90, 112, tick(89, 111, state)[0])[1])
        self.assertTrue(tick(90, 120, tick(12, 119, state)[0])[1])
        self.assertTrue(tick(90, 201, state)[1])

    def test_activity(self):
        with tempfile.TemporaryDirectory() as tmp:
            self.assertEqual(core.activity(tmp), "unknown")
            db = sqlite3.connect(Path(tmp) / "thread_history_1.sqlite")
            db.execute("create table thread_turns(status,started_at,first_user_item_id,turn_id,root_turn_id)")
            db.execute("insert into thread_turns values ('inProgress', 2500, 1, 1, 1)")
            db.execute("insert into thread_turns values ('completed', 2501, 2, 2, 1)")
            db.commit()
            self.assertEqual(core.activity(tmp, 3000), "working")
            self.assertEqual(core.activity(tmp, 7000), "waiting")
            db.execute("update thread_turns set status='completed'")
            db.commit()
            db.close()
            self.assertEqual(core.activity(tmp, 3000), "waiting")
