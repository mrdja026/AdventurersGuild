import os
os.environ["GUILD_LAB_TEST"] = "1"

import base64
import json
import time
import unittest
from fastapi.testclient import TestClient
import server as s


def plan(policy="Adventurer"):
    return dict(settings=s.BASE, policy=policy, posting="BrokenWall", formation="ProtectCasters",
                stance="Balanced", frequency=1, practices=1, paid=True, ranger=False)


class LabTests(unittest.TestCase):
    def setUp(self):
        self.client = TestClient(s.app, base_url="http://" + s.HOST)
        self.client.__enter__()
        self.addCleanup(self.client.__exit__, None, None, None)
        self.post = lambda path, body: self.client.post("/api/" + path, json=body, headers={"x-guild-lab":"1"})

    def test_contract(self):
        self.assertEqual(json.loads((s.ROOT / "openapi.json").read_text()), s.app.openapi())
        self.assertEqual(self.client.get("/api/library", headers={"host":"external"}).status_code, 403)
        self.assertEqual(self.client.post("/api/actions", json={}).status_code, 403)
        self.assertEqual(self.client.post("/api/actions", json={}, headers={
            "origin":"http://other", "x-guild-lab":"1"}).status_code, 403)
        self.assertEqual(self.post("presets", dict(schemaVersion=1, name="A", plan={**plan(), "settings":{"cash":-2}})).status_code,422)

    def test_history(self):
        for i in (1,2):
            version = self.post("presets", dict(schemaVersion=1, name="A", plan=plan())).json()
            self.assertEqual(version["version"], i)
        spec = dict(seed=1, weeks=4, trials=100, a=plan(), b=plan())
        run = self.post("runs", spec).json()
        for _ in range(200):
            data = self.client.get("/api/runs/" + str(run["id"])).json()
            if data["state"] != "running":
                break
            time.sleep(.1)
        self.assertEqual(data["state"], "complete")
        a,b = data["results"]
        self.assertEqual(a,b)
        self.assertEqual(len(a["sample"][-1]),6)
        self.assertGreater(a["totals"][-1]["finished"],100)
        self.assertEqual(self.client.get("/api/library").json()["runs"][0]["spec"],spec)

    def test_policy_accounting(self):
        # Exercise all six policies and the hardest enemy under multiple time horizons.
        for a, b, weeks in [("Idle", "Custom", 26), ("Academy", "Optimizer", 52), ("Adventurer", "Casual", 1)]:
            challenger = plan(b)
            challenger["settings"] = {**s.BASE, "enemy":5, "turn":4000}
            request = s.Comparison(seed=39, weeks=weeks, trials=100, a=plan(a), b=challenger)
            for series in s.invoke("run", request.model_dump(), 120):
                result = s.Series.model_validate(series)
                self.assertEqual(len(result.totals), weeks)
                for week in result.totals:
                    self.assertLessEqual(week["wins"], week["finished"])
                    self.assertLessEqual(week["finished"], week["sent"])
                    self.assertEqual(week["cash"] - week["debt"],
                                     100*s.BASE["cash"] + week["work"] + week["bounty"] - week["bills"])

    def test_actions(self):
        settings = {**s.BASE, "cash":137}
        def act(action, confirm=None):
            return self.post("actions", dict(settings=settings, action=action, confirm=confirm or action, seed=39))
        self.assertEqual(act("defaults","wrong").status_code,409)
        self.assertEqual(act("defaults").status_code,200)
        self.assertEqual(s.game().defaults,settings)
        fixture = base64.b64decode(s.invoke("fixture", {"settings":s.BASE}))
        (s.HOME / "campaign.guild").write_bytes(fixture)
        self.assertEqual(act("migrate","stale").status_code,409)
        self.assertEqual(act("migrate",s.game().campaign.digest).status_code,200)
        self.assertEqual(next(s.HOME.glob("before-lab-*.guild")).read_bytes(),fixture)
        self.assertEqual(act("restore").status_code,200)
        self.assertEqual(s.game().defaults,s.BASE)
        self.assertEqual(s.game().campaign.settings,settings)
        self.assertEqual(act("launch").status_code,409)
