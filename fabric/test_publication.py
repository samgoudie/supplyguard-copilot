import json
from datetime import datetime, timezone
from types import SimpleNamespace
import unittest

from notebook import owner_is_terminal, owner_state_path, refresh_slot, refresh_snapshot, select_immutable_payload, verify_sql_refresh, verify_sql_release, verify_sql_stock


class ImmutablePublicationTests(unittest.TestCase):
    def test_scheduled_snapshot_uses_actual_generation_time_not_the_old_parameter(self):
        now = datetime(2026, 11, 18, 4, 17, 20, tzinfo=timezone.utc)
        self.assertEqual(refresh_snapshot("2026-11-17", True, now),
                         ("2026-11-18", "2026-11-18T04:17:20Z"))
        self.assertEqual(refresh_snapshot("2026-11-17", False, now), ("2026-11-17", None))

    def test_sql_sync_rejects_missing_failed_not_run_and_duplicate_tables(self):
        good = [dict(tableName="dbo.sg_products", status="Success"), dict(tableName="sg_risk_by_site", status="Success")]
        verify_sql_refresh(good, {"sg_products", "sg_risk_by_site"})
        for rows in (good[:1], good+[good[0]], [good[0], good[0]],
                     [good[0], dict(tableName="sg_risk_by_site", status="NotRun")],
                     [good[0], dict(tableName="sg_risk_by_site", status="Failure")]):
            with self.subTest(rows=rows), self.assertRaises(RuntimeError):
                verify_sql_refresh(rows, {"sg_products", "sg_risk_by_site"})

    def test_owner_identity_is_scoped_and_unknown_records_fail_closed(self):
        run_id = "a"*32
        self.assertIsNone(owner_state_path({}))
        self.assertEqual(owner_state_path(dict(runId=run_id)), f"simulations/runs/{run_id}/state.json")
        self.assertEqual(owner_state_path(dict(runId=run_id, operationKind="baseline-refresh")),
                         f"refreshes/runs/{run_id}/state.json")
        for owner in (dict(runId="../latest"), dict(runId=run_id, operationKind="unknown")):
            with self.assertRaises(RuntimeError):
                owner_state_path(owner)
        self.assertFalse(owner_is_terminal(dict(status="cleanupRequired")))
        with self.assertRaises(RuntimeError):
            owner_is_terminal(dict(status="unrecognised"))

    def test_not_run_requires_a_recent_successful_sync_and_never_ignores_errors(self):
        generated = datetime(2026, 11, 17, 17, 43, tzinfo=timezone.utc)
        row = dict(tableName="dbo.sg_products", status="NotRun",
                   lastSuccessfulSyncDateTime="2026-11-17T17:50:38.3114664Z")
        verify_sql_refresh([row], {"sg_products"}, generated)
        for change in (dict(lastSuccessfulSyncDateTime="2026-11-17T17:42:00Z"),
                       dict(lastSuccessfulSyncDateTime=None),
                       dict(lastSuccessfulSyncDateTime="not-a-time"),
                       dict(lastSuccessfulSyncDateTime="2026-11-17T17:50:00"),
                       dict(error=dict(errorCode="SyncFailed")),
                       dict(status="Failure"), dict(status="Unknown")):
            with self.subTest(change=change), self.assertRaises(RuntimeError):
                verify_sql_refresh([row | change], {"sg_products"}, generated)

    def test_every_requested_sql_table_is_checked_and_missing_release_rows_stop_acceptance(self):
        expected = {"products": 50, "risk_by_site": 500, "forecast_weekly": 13000, "supply_signals": 15}
        checked = []
        def count(name):
            checked.append(name)
            return expected[name]
        verify_sql_release(expected, count)
        self.assertEqual(checked, list(expected))
        with self.assertRaisesRegex(RuntimeError, "sg_supply_signals"):
            verify_sql_release(expected, lambda name: 0 if name == "supply_signals" else expected[name])

    def test_sql_stock_must_match_each_generated_medicine_not_just_table_counts(self):
        medicines = [dict(id="MED-1042", stock=dict(onHand=6324, dailyDemand=402.4287))]
        good = dict(medicine_id="MED-1042", on_hand=6324, daily_demand=402.42870000001)
        verify_sql_stock([good], medicines)
        for rows in ([], [good, good], [good | dict(medicine_id="unknown")],
                     [good | dict(on_hand=6323)], [good | dict(daily_demand=402.43)]):
            with self.subTest(rows=rows), self.assertRaises(RuntimeError):
                verify_sql_stock(rows, medicines)

    def test_refresh_waits_for_a_scenario_and_records_failure_without_releasing_its_owner(self):
        run_id, previous = "a"*32, "b"*32
        owner_name = "simulations/capacity-owner.json"
        store = {owner_name: dict(runId=previous),
                 f"simulations/runs/{previous}/state.json": dict(status="running")}
        def blob(method, name, content=None, condition=None, expected=(200,)):
            if name.endswith("?comp=lease"):
                return SimpleNamespace(status_code=201 if condition["x-ms-lease-action"] == "acquire" else 200)
            if method == "GET":
                return SimpleNamespace(status_code=200, json=lambda: store[name])
            store[name] = json.loads(content)
            return SimpleNamespace(status_code=201, headers={})
        now = datetime(2026, 11, 17, 16, tzinfo=timezone.utc)
        with refresh_slot(blob, run_id, "c"*64, now) as claimed:
            self.assertFalse(claimed)
        self.assertEqual(store[owner_name]["runId"], previous)
        self.assertEqual(store[f"refreshes/runs/{run_id}/state.json"]["status"], "skipped")
        store[f"simulations/runs/{previous}/state.json"]["status"] = "completed"
        run_id = "d"*32
        with self.assertRaisesRegex(RuntimeError, "publication failed"):
            with refresh_slot(blob, run_id, "c"*64, now) as claimed:
                self.assertTrue(claimed)
                raise RuntimeError("publication failed")
        self.assertEqual(store[owner_name], dict(runId=run_id, operationKind="baseline-refresh"))
        self.assertEqual(store[f"refreshes/runs/{run_id}/state.json"]["status"], "failed")

    def test_new_blob_does_not_read_or_rewrite_existing_content(self):
        payload = b'{"publishedAt":"now","stock":100}'
        def unexpected_read():
            self.fail("A new blob must not read an existing release.")
        self.assertEqual(payload, select_immutable_payload(
            SimpleNamespace(status_code=201, headers={}), payload, unexpected_read))

    def test_conditional_and_hns_already_exists_preserve_original_bytes(self):
        existing = b'{"publishedAt":"original","stock":100}'
        payload = b'{"publishedAt":"retry","stock":100}'
        for status, headers in ((412, {}), (409, {"x-ms-error-code": "BlobAlreadyExists"})):
            self.assertEqual(existing, select_immutable_payload(
                SimpleNamespace(status_code=status, headers=headers), payload, lambda: existing))

    def test_unrelated_conflicts_are_not_treated_as_idempotent_success(self):
        for headers in ({}, {"x-ms-error-code": "LeaseIdMissing"}):
            with self.assertRaisesRegex(RuntimeError, "publication conflict"):
                select_immutable_payload(SimpleNamespace(status_code=409, headers=headers), b"{}", lambda: b"{}")

    def test_changed_content_is_rejected_even_when_blob_already_exists(self):
        existing = json.dumps({"publishedAt": "original", "stock": 100}).encode()
        payload = json.dumps({"publishedAt": "retry", "stock": 101}).encode()
        with self.assertRaisesRegex(RuntimeError, "different content"):
            select_immutable_payload(SimpleNamespace(status_code=409, headers={
                "x-ms-error-code": "BlobAlreadyExists"}), payload, lambda: existing)


if __name__ == "__main__":
    unittest.main()
