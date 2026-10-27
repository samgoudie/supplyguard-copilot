from copy import deepcopy
from hashlib import sha256
import unittest

from simulation import canonical, simulate
from simulation_notebook import validate_blob_target


def baseline():
    medicines = []
    for name in ("MED-A", "MED-B"):
        stock = 100
        weeks = []
        for week in range(1, 27):
            weeks.append(dict(week=week, demand=70, plannedReceipts=70, netStock=stock))
        medicines.append(dict(id=name, product=dict(name=name), stock=dict(onHand=100),
                              outlook=dict(forecast=weeks)))
    return dict(releaseId="sg-" + "c" * 24, asOf="2026-10-27T00:00:00Z", medicines=medicines)


def request(**changes):
    return dict(runId="a" * 32, name="Test logistics disruption", computeConsent=True, preset="cyber-outage", medicineIds=["MED-A"],
                baselineReleaseId="sg-" + "c" * 24, baselineSha256="b" * 64,
                startDay=1, durationDays=30, demandIncreasePercent=0,
                receiptReductionPercent=100, recovery="lost", **changes)


class SimulationTests(unittest.TestCase):
    def test_exact_thirty_day_outage_and_unaffected_product(self):
        source = baseline()
        original = deepcopy(source)
        rows, result = simulate(source, request())
        affected = [row for row in rows if row["medicine_id"] == "MED-A"]
        self.assertEqual(sum(row["scenario_receipts"] == 0 for row in affected), 30)
        self.assertEqual(affected[30]["scenario_receipts"], 10)
        self.assertEqual(source, original)
        self.assertEqual(result["medicines"][1]["baselineBalances"], result["medicines"][1]["scenarioBalances"])
        self.assertEqual(result["medicines"][0]["scenarioFirstShortfallDay"], 10)
        self.assertEqual(result["medicines"][0]["additionalEndUnmetUnits"], 200)

    def test_no_change_is_exactly_baseline(self):
        params = request()
        params["receiptReductionPercent"] = 0
        _, result = simulate(baseline(), params)
        for medicine in result["medicines"]:
            self.assertEqual(medicine["baselineBalances"], medicine["scenarioBalances"])

    def test_catch_up_and_partial_week(self):
        params = request()
        params.update(startDay=3, durationDays=30, recovery="catch-up")
        rows, _ = simulate(baseline(), params)
        rows = [row for row in rows if row["medicine_id"] == "MED-A"]
        self.assertEqual(rows[1]["scenario_receipts"], 10)
        self.assertEqual(rows[2]["scenario_receipts"], 0)
        self.assertEqual(rows[31]["scenario_receipts"], 0)
        self.assertEqual(rows[32]["scenario_receipts"], 310)
        self.assertEqual(rows[-1]["scenario_balance"], rows[-1]["baseline_balance"])

    def test_demand_surge_and_determinism(self):
        params = request()
        params.update(preset="pandemic", demandIncreasePercent=50, receiptReductionPercent=0, durationDays=14)
        first = simulate(baseline(), params)
        self.assertEqual(first, simulate(baseline(), params))
        self.assertEqual(first[0][0]["scenario_demand"], 15)
        self.assertEqual(first[0][14]["scenario_demand"], 10)

    def test_last_day_preserves_unreceived_backlog(self):
        params = request()
        params.update(startDay=182, durationDays=1, recovery="catch-up")
        _, result = simulate(baseline(), params)
        self.assertEqual(result["medicines"][0]["pendingCatchUpUnits"], 10)

    def test_rejects_bad_or_changed_baseline(self):
        for change in (dict(startDay=0), dict(durationDays=183), dict(demandIncreasePercent=float("nan")),
                       dict(medicineIds=["missing"]), dict(medicineIds=["MED-A", "MED-A"]),
                       dict(baselineReleaseId="other"), dict(recovery="invent"),
                       dict(computeConsent=False), dict(baselineSha256="missing")):
            params = request()
            params.update(change)
            with self.assertRaises(ValueError):
                simulate(baseline(), params)
        source = baseline()
        source["medicines"][0]["outlook"]["forecast"][0]["netStock"] = 999
        with self.assertRaises(ValueError):
            simulate(source, request())

    def test_isolated_publication_never_accepts_baseline_writes(self):
        run = "a" * 32
        validate_blob_target("PUT", f"simulations/runs/{run}/result.json", run)
        validate_blob_target("GET", "release-sg-" + "b" * 24 + ".json", run)
        for method, name in (("PUT", "latest.json"), ("PUT", "release-sg-" + "b" * 24 + ".json"),
                             ("PUT", "simulations/runs/" + "c" * 32 + "/result.json"),
                             ("PUT", f"simulations/runs/{run}/../../latest.json")):
            with self.assertRaises(ValueError):
                validate_blob_target(method, name, run)

    def test_daily_totals_and_balances_conserve_units(self):
        source = baseline()
        stock = 100
        for week in source["medicines"][0]["outlook"]["forecast"]:
            week["demand"] = 70.31
            week["plannedReceipts"] = 71.53
            stock += 1.22
            week["netStock"] = round(stock, 2)
        rows, _ = simulate(source, request())
        product = [row for row in rows if row["medicine_id"] == "MED-A"]
        for start in range(0, 182, 7):
            self.assertAlmostEqual(sum(row["baseline_demand"] for row in product[start:start+7]), 70.31, places=5)
            self.assertAlmostEqual(sum(row["baseline_receipts"] for row in product[start:start+7]), 71.53, places=5)
        for previous, row in zip([dict(scenario_balance=100)] + product[:-1], product):
            self.assertAlmostEqual(previous["scenario_balance"] + row["scenario_receipts"] - row["scenario_demand"],
                                   row["scenario_balance"], places=3)


if __name__ == "__main__":
    unittest.main()
