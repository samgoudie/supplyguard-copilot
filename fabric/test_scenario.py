import copy
from datetime import date, datetime, timedelta
from hashlib import sha256
from pathlib import Path
import unittest

from scenario import Config, _prediction, canonical, catalogue, generate, outlook, validate, validate_outlook_demo


SOURCE_HASH = sha256(Path(__file__).with_name("scenario.py").read_bytes()).hexdigest()


class ScenarioTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.config = Config("2026-10-26", SOURCE_HASH, products=6, sites=2, suppliers=2, days=90)
        cls.tables, cls.serving = generate(cls.config)

    def test_pilot_counts_and_catalogue_mapping(self):
        self.assertEqual(len(catalogue()), 50)
        self.assertEqual(len(self.tables["inventory_daily"]), 1080)
        self.assertEqual(len(self.tables["demand_daily"]), 1080)
        self.assertEqual(len(self.tables["supplier_daily"]), 1080)
        self.assertEqual(len(self.tables["forecast_weekly"]), 312)
        self.assertEqual(self.serving["medicines"][0]["id"], "MED-1042")
        self.assertEqual(self.serving["medicines"][5]["product"]["name"], "Apixaban")
        self.assertEqual(self.serving["sourceKind"], "fabric-scenario")

    def test_identical_configuration_reproduces_every_row_and_release(self):
        tables, serving = generate(self.config)
        self.assertEqual(sha256(canonical(tables)).digest(), sha256(canonical(self.tables)).digest())
        self.assertEqual(serving, self.serving)

    def test_inventory_and_receipt_checks_reject_corruption(self):
        tables = copy.deepcopy(self.tables)
        tables["inventory_daily"][0]["closing_units"] += 1
        with self.assertRaisesRegex(ValueError, "conservation"):
            validate(tables, self.serving, self.config)
        tables = copy.deepcopy(self.tables)
        tables["receipts"][0]["units"] += 1
        with self.assertRaisesRegex(ValueError, "reconcile"):
            validate(tables, self.serving, self.config)

    def test_scenario_creates_unmet_demand_and_excluded_alternatives(self):
        self.assertGreater(sum(r["unmet_units"] for r in self.tables["demand_daily"]), 0)
        self.assertTrue(any(not c["eligible"] for m in self.serving["medicines"] for c in m["suppliers"]))
        self.assertTrue(self.tables["scenario_events"])
        self.assertFalse(any("restricted_training_label" in r for r in self.tables["weekly_demand"]))

    def test_outlook_demo_delays_shortfalls_and_has_a_viable_premium_option(self):
        _, release = generate(Config("2026-11-18", SOURCE_HASH), outlook_demo=True)
        validate_outlook_demo(release)
        first_gaps = []
        for medicine in release["medicines"]:
            self.assertGreater(medicine["stock"]["onHand"], 0)
            weeks = medicine["outlook"]["forecast"]
            self.assertEqual(len(weeks), 26)
            self.assertTrue(any(week["plannedReceipts"] > week["demand"] for week in weeks))
            self.assertTrue(any(week["plannedReceipts"] == 0 and week["demand"] > 0 for week in weeks))
            gap = next((week for week in weeks if week["netStock"] <= 0), None)
            if gap:
                first_gaps.append(gap["week"])
                peak = -min(week["netStock"] for week in weeks)
                self.assertTrue(any(c["eligible"] and c["availableUnits"] >= peak and
                                    c["leadDays"] < (gap["week"] - 1) * 7 and
                                    (q := c.get("quote")) and q["offeredUnitPrice"] > q["usualUnitPrice"]
                                    for c in medicine["suppliers"]), medicine["id"])
        self.assertEqual(len(first_gaps), 4)
        self.assertGreater(min(first_gaps), 5)
        self.assertTrue(all(any(low <= week <= high for week in first_gaps)
                            for low, high in ((6, 8), (9, 17), (18, 26))))
        damaged = copy.deepcopy(release)
        damaged["medicines"][0]["stock"]["onHand"] = 0
        with self.assertRaisesRegex(ValueError, "50 medicines in stock"):
            validate_outlook_demo(damaged)
        damaged = copy.deepcopy(release)
        at_risk = next(m for m in damaged["medicines"]
                       if any(w["netStock"] <= 0 for w in m["outlook"]["forecast"]))
        at_risk["suppliers"] = []
        with self.assertRaisesRegex(ValueError, "viable premium quote"):
            validate_outlook_demo(damaged)

    def test_site_unmet_demand_reconciles_to_the_full_28_day_window(self):
        for risk in self.tables["risk_by_site"]:
            rows = [r for r in self.tables["demand_daily"]
                    if r["medicine_id"] == risk["medicine_id"] and r["site_id"] == risk["site_id"]][-28:]
            self.assertEqual(risk["unmet_last_28_days"], sum(r["unmet_units"] for r in rows))

    def test_receipts_must_reconcile_to_site_and_supplier_dates(self):
        tables = copy.deepcopy(self.tables)
        tables["receipts"][0]["receipt_date"] = "2020-01-01"
        with self.assertRaisesRegex(ValueError, "reconcile"):
            validate(tables, self.serving, self.config)

    def test_forecast_does_not_mutate_history_and_has_finite_bounded_demand(self):
        medicine = self.serving["medicines"][1]
        history = copy.deepcopy(medicine["outlook"]["history"])
        result = outlook(history, 100, 20, 0.8, date(2026, 10, 26))
        self.assertEqual(history, medicine["outlook"]["history"])
        self.assertEqual(len(result["forecast"]), 26)
        for row in result["forecast"]:
            self.assertLessEqual(0, row["demandLow"])
            self.assertLessEqual(row["demandLow"], row["demand"])
            self.assertLessEqual(row["demand"], row["demandHigh"])
        self.assertTrue(all(row["origins"] > 0 for row in result["backtests"]))

    def test_zero_demand_bound_remains_a_spark_double(self):
        history = [dict(demand=value) for value in [100, 0]*13]
        result = outlook(history, 100, 20, 0.8, date(2026, 10, 26))
        self.assertTrue(any(row["demandLow"] == 0.0 for row in result["forecast"]))
        self.assertTrue(all(type(row["demandLow"]) is float for row in result["forecast"]))

    def test_full_dataset_has_consistent_spark_scalar_schemas(self):
        tables, serving = generate(Config("2026-10-26", SOURCE_HASH))
        groups = dict(stable=0, early=0, urgent=0, shortage=0)
        for medicine in serving["medicines"]:
            first = next((w["week"] for w in medicine["outlook"]["forecast"] if w["netStock"] <= 0), None)
            if medicine["stock"]["onHand"] == 0:
                groups["shortage"] += 1
            elif first is None:
                groups["stable"] += 1
            elif first <= 3:
                groups["urgent"] += 1
            else:
                self.assertIn(first, (6, 7, 8))
                groups["early"] += 1
            self.assertTrue(all(s["knownAt"] <= serving["asOf"] for s in medicine["planning"]["signals"]))
            self.assertTrue(all(r["status"] == "assumed" for r in medicine["planning"]["receipts"]),
                            "A generated reorder policy must not claim supplier-confirmed deliveries.")
        self.assertEqual(groups, dict(stable=35, early=10, urgent=3, shortage=2))
        self.assertEqual(serving["schemaVersion"], 2)
        self.assertEqual(len(tables["supply_signals"]), 15)
        self.assertEqual(len(tables["planned_receipts"]),
                         sum(len(m["planning"]["receipts"]) for m in serving["medicines"]))
        self.assertTrue(any(row["demand_low"] == 0.0 for row in tables["forecast_weekly"]))
        for name, rows in tables.items():
            self.assertTrue(rows, name)
            schema = {key: type(value) for key, value in rows[0].items()}
            self.assertTrue(all(value in (bool, int, float, str) for value in schema.values()), name)
            if self.tables[name]:
                self.assertEqual(schema, {key: type(value) for key, value in self.tables[name][0].items()}, name)
            for row in rows:
                if row.keys() != schema.keys() or any(type(row[key]) is not kind for key, kind in schema.items()):
                    self.fail(f"Inconsistent Spark scalar schema in {name}.")

    def test_future_unknown_notices_cannot_influence_the_forecast(self):
        as_of = date(2026, 11, 17)
        history = [dict(demand=100) for _ in range(26)]
        signal = dict(knownAt="2026-11-18T00:00:00Z", effectiveFrom="2026-11-18T00:00:00Z",
                      effectiveUntil="2027-05-01T00:00:00Z", receiptFactor=0.0, demandMultiplier=1.0)
        baseline = outlook(history, 100, 14, 1, as_of, [])
        self.assertEqual(outlook(history, 100, 14, 1, as_of, [signal]), baseline)
        signal["knownAt"] = "2026-11-16T00:00:00Z"
        forecast = outlook(history, 100, 14, 1, as_of, [signal])
        self.assertTrue(any(w["netStock"] <= 0 for w in forecast["forecast"]))
        self.assertEqual(forecast["backtests"], baseline["backtests"])

    def test_scope_and_release_identity(self):
        with self.assertRaises(ValueError):
            Config("2026-10-26", SOURCE_HASH, products=51)
        with self.assertRaises(ValueError):
            Config("2026-10-26", "not-a-source-hash")
        changed = Config("2026-10-26", "a"*64, products=6, sites=2, suppliers=2, days=90)
        self.assertNotEqual(changed.release_id, self.config.release_id)

    def test_intraday_snapshot_is_generated_consistently_and_has_its_own_release(self):
        config = Config("2026-10-26", SOURCE_HASH, products=6, sites=2, suppliers=2, days=90,
                        snapshot_at="2026-10-26T16:30:00Z")
        tables, serving = generate(config)
        self.assertNotEqual(config.release_id, self.config.release_id)
        self.assertEqual(serving["asOf"], config.snapshot_at)
        self.assertEqual(serving["config"]["snapshot_at"], config.snapshot_at)
        self.assertTrue(all(m["stock"]["observedAt"] == config.snapshot_at and
                            m["outlook"]["asOf"] == config.snapshot_at for m in serving["medicines"]))
        origin = datetime.fromisoformat(config.snapshot_at.replace("Z", "+00:00"))
        for medicine in serving["medicines"]:
            self.assertTrue(all(s["observedAt"] == config.snapshot_at for s in medicine["suppliers"]))
            for week in medicine["outlook"]["forecast"]:
                self.assertEqual(datetime.fromisoformat(week["weekEnding"].replace("Z", "+00:00")),
                                 origin+timedelta(days=7*week["week"]))
        self.assertTrue(all(row["as_of"] == config.snapshot_at for row in tables["risk_by_site"]))
        self.assertEqual([m["stock"]["onHand"] for m in serving["medicines"]],
                         [m["stock"]["onHand"] for m in self.serving["medicines"]])
        self.assertNotIn("snapshot_at", self.serving["config"])
        self.assertEqual(generate(config)[1], serving)

    def test_snapshot_time_cannot_claim_a_different_day_or_unspecified_timezone(self):
        for value in ("2026-10-27T00:00:00Z", "2026-10-26T12:00:00", "2026-10-26T12:00:00+01:00"):
            with self.subTest(value=value), self.assertRaises(ValueError):
                Config("2026-10-26", SOURCE_HASH, snapshot_at=value)

    def test_history_lead_days_are_derived_from_actual_receipts(self):
        orders = {o["order_id"]: o for o in self.tables["orders"]}
        weighted = {}
        for receipt in self.tables["receipts"]:
            day = date.fromisoformat(receipt["receipt_date"])
            ending = str(day+timedelta(days=6-day.weekday()))
            key = (receipt["medicine_id"], receipt["site_id"], ending)
            totals = weighted.setdefault(key, [0, 0])
            totals[0] += receipt["units"]*(day-date.fromisoformat(orders[receipt["order_id"]]["ordered_date"])).days
            totals[1] += receipt["units"]
        for row in self.tables["weekly_demand"]:
            expected = weighted.get((row["medicine_id"], row["site_id"], row["week_ending"]), [0, 0])
            self.assertEqual([row["receipt_lead_unit_days"], row["receipt_lead_units"]], expected)
            self.assertEqual(row["receipt_lead_units"], row["received_units"])
        for medicine in self.serving["medicines"]:
            for week in medicine["outlook"]["history"]:
                rows = [r for r in self.tables["weekly_demand"]
                        if r["medicine_id"] == medicine["id"] and r["week_ending"] == week["weekEnding"][:10]]
                units = sum(r["receipt_lead_units"] for r in rows)
                total = sum(r["receipt_lead_unit_days"] for r in rows)
                expected = -(-total//units) if units else 0
                self.assertEqual(week["supplierLeadDays"], expected)
        self.assertTrue(any(w["supplierLeadDays"] > 0 for m in self.serving["medicines"]
                            for w in m["outlook"]["history"]))

    def test_backtests_use_real_holdouts_and_predictions_ignore_future_values(self):
        _, serving = generate(Config("2026-10-26", SOURCE_HASH, products=1, sites=1, suppliers=1, days=365))
        medicine = serving["medicines"][0]
        values = [w["demand"] for w in medicine["outlook"]["history"]]
        self.assertEqual([b["horizonWeeks"] for b in medicine["outlook"]["backtests"]], [6, 8])
        self.assertTrue(all(b["origins"] > 20 for b in medicine["outlook"]["backtests"]))
        for count in (12, 30, 45):
            for horizon in (6, 8):
                changed_future = values[:count]+[10**9]*(len(values)-count)
                self.assertEqual(_prediction(values, count, horizon), _prediction(changed_future, count, horizon))
        extended = values*2
        changed_future = extended[:70]+[10**9]*(len(extended)-70)
        self.assertEqual(_prediction(extended, 70, 8), _prediction(changed_future, 70, 8))


if __name__ == "__main__":
    unittest.main()
