"""Fabric execution wrapper. The publisher places scenario.py in the preceding cell."""

import json
from contextlib import contextmanager, nullcontext
from datetime import date, datetime, timedelta, timezone
from math import isclose
import re
from threading import Event, Timer
from uuid import UUID, uuid4


def refresh_snapshot(as_of, automatic, now):
    if not isinstance(automatic, bool) or now.utcoffset() != timedelta(0):
        raise ValueError("Refresh mode must be explicit and generation time must be UTC.")
    if automatic:
        return now.date().isoformat(), now.replace(microsecond=0).isoformat().replace("+00:00", "Z")
    date.fromisoformat(as_of)
    return as_of, None


def owner_state_path(owner):
    run_id = owner.get("runId")
    if not run_id:
        return None
    if not re.fullmatch("[0-9a-f]{32}", run_id):
        raise RuntimeError("Capacity ownership record has an invalid run ID.")
    kind = owner.get("operationKind", "scenario")
    if kind not in ("scenario", "baseline-refresh"):
        raise RuntimeError("Unknown capacity operation requires operator reconciliation.")
    prefix = "refreshes/runs" if kind == "baseline-refresh" else "simulations/runs"
    return f"{prefix}/{run_id}/state.json"


def owner_is_terminal(state):
    status = state.get("status")
    if status in ("completed", "failed", "cancelled", "skipped"):
        return True
    if status in ("queued", "resuming", "submitting", "running", "cancelling", "finalizing", "cleanupRequired"):
        return False
    raise RuntimeError("Unknown capacity-owner state requires operator reconciliation.")


def verify_sql_refresh(statuses, table_names, generated_at=None):
    expected = set(table_names)
    if not isinstance(statuses, list) or len(statuses) != len(expected):
        raise RuntimeError("SQL metadata returned an incomplete table status list.")
    seen = set()
    for row in statuses:
        if not isinstance(row, dict) or not isinstance(row.get("tableName"), str):
            raise RuntimeError("SQL metadata returned an invalid table status.")
        name, status = row["tableName"].split(".")[-1], row.get("status")
        if name not in expected or name in seen:
            raise RuntimeError(f"SQL metadata returned an unexpected or duplicate table: {name}.")
        seen.add(name)
        if row.get("error") or status not in ("Success", "NotRun"):
            raise RuntimeError(f"SQL metadata did not confirm {name}: {status}.")
        if status == "NotRun":
            try:
                value = row.get("lastSuccessfulSyncDateTime")
                if not isinstance(value, str):
                    raise ValueError("Missing successful sync time.")
                synced_at = datetime.fromisoformat(value.replace("Z", "+00:00"))
                recent = generated_at is not None and synced_at.utcoffset() == timedelta(0) and synced_at >= generated_at
            except (KeyError, TypeError, ValueError):
                recent = False
            if not recent:
                raise RuntimeError(f"SQL metadata did not confirm a recent sync for {name}: NotRun.")


def verify_sql_release(table_counts, count_rows):
    for name, expected in table_counts.items():
        actual = count_rows(name)
        if actual != expected:
            raise RuntimeError(f"SQL release table sg_{name} is incomplete: {actual}/{expected}.")


def verify_sql_stock(rows, medicines):
    expected = {item["id"]: item["stock"] for item in medicines}
    seen = set()
    for row in rows:
        medicine = row["medicine_id"]
        if medicine not in expected or medicine in seen:
            raise RuntimeError("SQL stock contains an unexpected or duplicate medicine.")
        seen.add(medicine)
        stock = expected[medicine]
        if row["on_hand"] != stock["onHand"] or not isclose(
                row["daily_demand"], stock["dailyDemand"], rel_tol=0, abs_tol=0.0001):
            raise RuntimeError(f"SQL stock differs from the generated serving snapshot for {medicine}.")
    if seen != set(expected):
        raise RuntimeError("SQL stock is missing generated medicines.")


@contextmanager
def refresh_slot(blob, run_id, source_hash, now):
    owner_name = "simulations/capacity-owner.json"
    lease_id = str(UUID(run_id))
    state_name = f"refreshes/runs/{run_id}/state.json"
    state = dict(id=run_id, operationKind="baseline-refresh", sourceHash=source_hash,
                 startedAt=now.isoformat(), deadline=(now+timedelta(hours=1)).isoformat())
    current = blob("GET", owner_name, expected=(200, 404))
    if current.status_code == 404:
        created = blob("PUT", owner_name, b"{}", {"If-None-Match": "*"}, expected=(201, 409, 412))
        if created.status_code == 409 and created.headers.get("x-ms-error-code") != "BlobAlreadyExists":
            raise RuntimeError("Capacity lock initialisation was not confirmed.")
    lease = blob("PUT", owner_name+"?comp=lease", condition={
        "x-ms-lease-action": "acquire", "x-ms-lease-duration": "60",
        "x-ms-proposed-lease-id": lease_id}, expected=(201, 409))
    claimed = False
    if lease.status_code == 201:
        try:
            owner = blob("GET", owner_name).json()
            path = owner_state_path(owner)
            blocked = path is not None and not owner_is_terminal(blob("GET", path).json())
            if not blocked:
                state["status"] = "running"
                blob("PUT", state_name, json.dumps(state).encode(), {"If-None-Match": "*"}, expected=(201,))
                blob("PUT", owner_name, json.dumps(dict(runId=run_id, operationKind="baseline-refresh")).encode(),
                     {"x-ms-lease-id": lease_id}, expected=(201,))
                claimed = True
        finally:
            blob("PUT", owner_name+"?comp=lease", condition={
                "x-ms-lease-action": "release", "x-ms-lease-id": lease_id}, expected=(200,))
    if not claimed:
        state.update(status="skipped", reason="Another capacity operation is active; no baseline was changed.")
        blob("PUT", state_name, json.dumps(state).encode(), {"If-None-Match": "*"}, expected=(201,))
        yield False
        return
    try:
        yield True
    except BaseException:
        state.update(status="failed", finishedAt=datetime.now(timezone.utc).isoformat())
        blob("PUT", state_name, json.dumps(state).encode(), expected=(201,))
        raise
    else:
        state.update(status="completed", finishedAt=datetime.now(timezone.utc).isoformat())
        blob("PUT", state_name, json.dumps(state).encode(), expected=(201,))


@contextmanager
def spark_budget(context, run_id):
    expired = Event()
    context.setJobGroup(run_id, "SupplyGuard bounded synthetic refresh", interruptOnCancel=True)

    def cancel():
        expired.set()
        context.cancelJobGroup(run_id)

    timer = Timer(3600, cancel)
    timer.daemon = True
    timer.start()

    def check():
        if expired.is_set():
            raise TimeoutError("Synthetic refresh exceeded its one-hour execution budget.")
    try:
        yield check
    finally:
        timer.cancel()
        context.setLocalProperty("spark.jobGroup.id", None)
        context.setLocalProperty("spark.job.description", None)


def select_immutable_payload(response, payload, read_existing):
    if response.status_code == 201:
        return payload
    if response.status_code != 412 and not (
            response.status_code == 409 and response.headers.get("x-ms-error-code") == "BlobAlreadyExists"):
        raise RuntimeError(f"Immutable publication conflict: HTTP {response.status_code}.")
    existing = read_existing()
    previous, current = json.loads(existing), json.loads(payload)
    # Publication time is not part of deterministic generated content.
    previous.pop("publishedAt")
    current.pop("publishedAt")
    if previous != current:
        raise RuntimeError("Immutable release already exists with different content.")
    return existing


def run_fabric():
    import ipaddress
    import socket
    from email.utils import format_datetime
    import notebookutils
    import requests
    from pyspark.sql.types import BooleanType, DoubleType, LongType, StringType, StructField, StructType

    if run_mode not in ("pilot", "full"):
        raise ValueError("Expected pilot or full run mode.")
    if storage_account != "stsglakedevdef4" or serving_container != "fabric-serving":
        raise ValueError("Publication target is outside the approved scope.")
    if workspace_id != "20eee20c-3de0-4ff4-9e49-fa97788979cf" or lakehouse_id != "f6f6e1ec-2d3a-46a2-a4d7-8d6993ba52d2":
        raise ValueError("Refresh workspace or Lakehouse is outside the approved scope.")
    automatic = globals().get("automatic_refresh", False)
    if automatic and run_mode != "full":
        raise ValueError("Only a complete publication may use scheduled refresh.")
    host = f"{storage_account}.blob.core.windows.net"
    addresses = sorted({item[4][0] for item in socket.getaddrinfo(host, 443, type=socket.SOCK_STREAM)})
    if not addresses or any(not ipaddress.ip_address(value).is_private for value in addresses):
        raise RuntimeError("Storage DNS did not resolve exclusively to private addresses.")

    session = requests.Session()
    base = f"https://{host}/{serving_container}/"

    def blob(method, name, content=None, condition=None, expected=(200,)):
        headers = {"Authorization": "Bearer "+notebookutils.credentials.getToken("storage"),
                   "x-ms-version": "2023-11-03",
                   "x-ms-date": format_datetime(datetime.now(timezone.utc), usegmt=True)}
        if content is not None:
            headers.update({"x-ms-blob-type": "BlockBlob", "Content-Type": "application/json"})
        if condition:
            headers.update(condition)
        response = session.request(method, base+name, headers=headers, data=content, timeout=(20, 120))
        if response.status_code not in expected:
            raise RuntimeError(f"Private Blob {method} failed: HTTP {response.status_code}; "
                               f"request {response.headers.get('x-ms-request-id', 'unavailable')}; "
                               f"{response.text[:500]}")
        return response

    def fabric(method, path, body=None, expected=(200, 202), check=None):
        if check:
            check()
        response = session.request(method, "https://api.fabric.microsoft.com/v1/"+path,
            headers={"Authorization": "Bearer "+notebookutils.credentials.getToken("pbi")},
            json=body, timeout=(20, 120), allow_redirects=False)
        if response.status_code not in expected:
            raise RuntimeError(f"Fabric refresh verification failed: HTTP {response.status_code}.")
        return response

    workspace = fabric("GET", f"workspaces/{workspace_id}").json()
    capacities = fabric("GET", "capacities").json()
    capacity = [c for c in capacities["value"] if c["id"] == workspace.get("capacityId")]
    if workspace.get("capacityId") != "990f62a1-a1e6-4b90-bfe5-708aab538b14" or len(capacity) != 1 or \
            capacity[0]["sku"] != "F2" or capacity[0]["state"] != "Active":
        raise RuntimeError("The scheduled refresh is restricted to the existing active SupplyGuard F2.")
    settings = fabric("GET", f"workspaces/{workspace_id}/spark/settings").json()
    pools = fabric("GET", f"workspaces/{workspace_id}/spark/pools").json()
    pool = [p for p in pools["value"] if p["id"] == settings["pool"]["defaultPool"]["id"]]
    if len(pool) != 1 or pool[0]["name"] != "SupplyGuardSmall" or pool[0]["nodeSize"] != "Small" or \
            pool[0]["autoScale"]["enabled"] or pool[0]["autoScale"]["maxNodeCount"] > 3 or \
            pool[0]["dynamicExecutorAllocation"]["enabled"] or \
            settings["pool"]["customizeComputeEnabled"]:
        raise RuntimeError("The refresh compute configuration exceeds the approved bounded Small pool.")

    probe_name = "probe-"+sha256(canonical([workspace_id, as_of])).hexdigest()[:24]+".json"
    probe = canonical({"sourceKind": "generated-scenario-connectivity-probe", "workspaceId": workspace_id})
    blob("PUT", probe_name, probe, expected=(201,))
    if blob("GET", probe_name).content != probe:
        raise RuntimeError("Private write/read probe did not preserve content.")
    run_id = uuid4().hex

    def publish(check):
        generated_at = datetime.now(timezone.utc)
        day, timestamp = refresh_snapshot(as_of, automatic, generated_at)
        config = Config(day, source_hash, snapshot_at=timestamp,
                        **({"products": 6, "sites": 2, "suppliers": 2, "days": 90}
                           if run_mode == "pilot" else {}))
        check()
        tables, serving = generate(config, outlook_demo=True)
        if run_mode == "full":
            validate_outlook_demo(serving)
        release_id = config.release_id
        actual_counts, delta_bytes = {}, {}
        for name, rows in tables.items():
            if not rows:
                continue
            check()
            types = {bool: BooleanType, int: LongType, float: DoubleType, str: StringType}
            schema = StructType([StructField(k, types[type(v)](), nullable=False) for k, v in rows[0].items()])
            frame = spark.createDataFrame(rows, schema=schema)
            table = f"sg_{name}"
            (frame.write.format("delta").mode("overwrite").partitionBy("release_id")
             .option("replaceWhere", f"release_id = '{release_id}'").saveAsTable(table))
            actual = spark.table(table).where(f"release_id = '{release_id}'").count()
            if actual != len(rows):
                raise RuntimeError(f"Persisted table {table} is incomplete: {actual}/{len(rows)}.")
            actual_counts[name] = actual
            delta_bytes[name] = int(spark.sql(f"DESCRIBE DETAIL {table}").first()["sizeInBytes"])
            print(json.dumps({"table": table, "rows": actual, "deltaDataBytesAllReleases": delta_bytes[name]}))
        import com.microsoft.spark.fabric
        from com.microsoft.spark.fabric.Constants import Constants
        import time

        response = fabric("POST", f"workspaces/{workspace_id}/sqlEndpoints/0d08a5b6-eb16-4a87-838c-bba37a2aeeaa/refreshMetadata",
            dict(recreateTables=False, tables=[dict(schema="dbo", tableNames=[f"sg_{n}" for n in actual_counts])],
                 timeout=dict(timeUnit="Minutes", value=5)), check=check)
        if response.status_code == 202:
            operation = str(UUID(response.headers["x-ms-operation-id"]))
            for _ in range(40):
                time.sleep(15)
                status = fabric("GET", f"operations/{operation}", check=check).json()["status"]
                if status == "Succeeded":
                    response = fabric("GET", f"operations/{operation}/result", check=check)
                    break
                if status in ("Failed", "Cancelled", "Canceled"):
                    raise RuntimeError("SQL metadata refresh did not succeed.")
            else:
                raise TimeoutError("SQL metadata refresh exceeded ten minutes.")
        statuses = response.json()["value"]
        print(json.dumps({"sqlMetadata": [
            {"table": row.get("tableName"), "status": row.get("status"),
             "lastSuccessfulSyncDateTime": row.get("lastSuccessfulSyncDateTime")}
            for row in statuses if isinstance(row, dict)]}))
        verify_sql_refresh(statuses, {f"sg_{n}" for n in actual_counts}, generated_at)

        def sql_count(name):
            check()
            return (spark.read.option(Constants.DatabaseName, "SupplyGuardScenario")
                .synapsesql(f"SELECT COUNT_BIG(*) AS row_count FROM dbo.sg_{name} WHERE release_id = '{release_id}'")
                .first()["row_count"])
        verify_sql_release(actual_counts, sql_count)
        check()
        stock_rows = (spark.read.option(Constants.DatabaseName, "SupplyGuardScenario")
            .synapsesql("SELECT medicine_id, SUM(on_hand) AS on_hand, SUM(daily_demand) AS daily_demand "
                       f"FROM dbo.sg_risk_by_site WHERE release_id = '{release_id}' GROUP BY medicine_id")
            .collect())
        verify_sql_stock(stock_rows, serving["medicines"])
        check()
        serving.update(publishedAt=datetime.now(timezone.utc).isoformat(), workspaceId=workspace_id,
                       lakehouseId=lakehouse_id, rowCounts=actual_counts)
        payload = canonical(serving)
        filename = f"release-{release_id}.json"
        response = blob("PUT", filename, payload, {"If-None-Match": "*"}, expected=(201, 409, 412))
        payload = select_immutable_payload(response, payload, lambda: blob("GET", filename).content)
        payload_hash = sha256(payload).hexdigest()
        serving = json.loads(payload)
        if sha256(blob("GET", filename).content).hexdigest() != payload_hash:
            raise RuntimeError("Published serving release hash verification failed.")
        manifest = dict(schemaVersion=serving["schemaVersion"], sourceKind="fabric-scenario", releaseId=release_id,
                        blobName=filename, sha256=payload_hash, asOf=serving["asOf"], sourceHash=source_hash,
                        publishedAt=serving["publishedAt"], workspaceId=workspace_id, lakehouseId=lakehouse_id,
                        runMode=run_mode, servingBytes=len(payload), rowCounts=actual_counts,
                        deltaDataBytesAllReleases=delta_bytes, privateStorageDns=addresses,
                        privateReadWriteVerified=True, sqlReleaseVerified=True,
                        sqlVerifiedTables=len(actual_counts), sqlStockVerified=True,
                        automaticRefresh=automatic, refreshRunId=run_id if automatic else None)
        notebookutils.fs.put(f"Files/releases/{release_id}/validation.json", canonical(manifest).decode(), True)
        if run_mode == "full":
            check()
            current = blob("GET", "latest.json", expected=(200, 404))
            if current.status_code == 200:
                old = current.json()
                if datetime.fromisoformat(old["asOf"].replace("Z", "+00:00")) > datetime.fromisoformat(manifest["asOf"].replace("Z", "+00:00")):
                    raise RuntimeError("Refusing to move the latest pointer backwards.")
                condition = {"If-Match": current.headers["ETag"]}
            else:
                condition = {"If-None-Match": "*"}
            blob("PUT", "latest.json", canonical(manifest), condition, expected=(201,))
            if blob("GET", "latest.json").json()["sha256"] != payload_hash:
                raise RuntimeError("Latest pointer verification failed.")
        return manifest

    slot = refresh_slot(blob, run_id, source_hash, datetime.now(timezone.utc)) if automatic else nullcontext(True)
    with slot as claimed:
        if claimed:
            with spark_budget(spark.sparkContext, run_id) as check:
                result = publish(check)
        else:
            result = dict(status="Skipped", reason="Another capacity operation is active.", runMode=run_mode,
                          sourceHash=source_hash, refreshRunId=run_id)
    notebookutils.notebook.exit(json.dumps(result))


if "spark" in globals():
    run_fabric()
