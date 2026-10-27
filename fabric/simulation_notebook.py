"""Parameter cell: run_id (string). Precede this cell with simulation.py."""

import re


def validate_blob_target(method, name, run_id):
    if not re.fullmatch(r"[a-f0-9]{32}", run_id):
        raise ValueError("Invalid run ID.")
    prefix = f"simulations/runs/{run_id}/"
    if not (name.startswith(prefix) or re.fullmatch(r"release-sg-[a-f0-9]{24}\.json", name)):
        raise ValueError("Object is outside the isolated scenario/baseline namespace.")
    if ".." in name or (method != "GET" and not name.startswith(prefix)):
        raise ValueError("Baseline publications are read-only and paths must be canonical.")

def run_scenario_notebook():
    import ipaddress
    import socket
    from datetime import datetime, timezone
    from email.utils import format_datetime
    import notebookutils
    import requests
    from pyspark.sql.types import BooleanType, DoubleType, LongType, StringType, StructField, StructType

    if not re.fullmatch(r"[a-f0-9]{32}", run_id):
        raise ValueError("Invalid run ID.")
    host = "stsglakedevdef4.blob.core.windows.net"
    addresses = {entry[4][0] for entry in socket.getaddrinfo(host, 443, type=socket.SOCK_STREAM)}
    if not addresses or any(not ipaddress.ip_address(address).is_private for address in addresses):
        raise RuntimeError("Scenario storage must resolve exclusively to the private endpoint.")
    prefix = f"simulations/runs/{run_id}/"
    base = f"https://{host}/fabric-serving/"
    session = requests.Session()

    def blob(method, name, content=None, expected=(200,)):
        validate_blob_target(method, name, run_id)
        headers = {"Authorization": "Bearer " + notebookutils.credentials.getToken("storage"),
                   "x-ms-version": "2023-11-03",
                   "x-ms-date": format_datetime(datetime.now(timezone.utc), usegmt=True)}
        if content is not None:
            headers.update({"x-ms-blob-type": "BlockBlob", "Content-Type": "application/json",
                            "If-None-Match": "*"})
        response = session.request(method, base + name, headers=headers, data=content, timeout=(20, 120))
        if response.status_code not in expected:
            raise RuntimeError(f"Scenario Blob {method} failed: HTTP {response.status_code}.")
        return response

    request = blob("GET", prefix + "request.json").json()
    if request["runId"] != run_id:
        raise ValueError("Scenario request ID mismatch.")
    if not re.fullmatch(r"sg-[a-f0-9]{24}", request["baselineReleaseId"]):
        raise ValueError("Invalid baseline ID.")
    baseline_bytes = blob("GET", f"release-{request['baselineReleaseId']}.json").content
    if sha256(baseline_bytes).hexdigest() != request["baselineSha256"]:
        raise RuntimeError("Pinned baseline SHA-256 verification failed.")
    baseline = json.loads(baseline_bytes)
    if (baseline.get("sourceKind") != "fabric-scenario" or baseline.get("workspaceId") !=
            "20eee20c-3de0-4ff4-9e49-fa97788979cf" or baseline.get("lakehouseId") !=
            "f6f6e1ec-2d3a-46a2-a4d7-8d6993ba52d2"):
        raise ValueError("Baseline belongs to a different source/workspace/Lakehouse.")
    existing = blob("GET", prefix + "result.json", expected=(200, 404))
    if existing.status_code == 200:
        result = existing.json()
        if result.get("assumptions") != request or result.get("engineVersion") != ENGINE_VERSION:
            raise RuntimeError("A different result already occupies this immutable run ID.")
        notebookutils.notebook.exit(json.dumps({"runId": run_id, "sha256": sha256(existing.content).hexdigest()}))
        return
    rows, result = simulate(baseline, request)
    types = {bool: BooleanType, int: LongType, float: DoubleType, str: StringType}
    schema = StructType([StructField(key, types[type(value)](), nullable=False) for key, value in rows[0].items()])
    table = "sg_simulation_daily"
    (spark.createDataFrame(rows, schema=schema).write.format("delta").mode("overwrite")
     .partitionBy("run_id").option("replaceWhere", f"run_id = '{run_id}'").saveAsTable(table))
    if spark.table(table).where(f"run_id = '{run_id}'").count() != len(rows):
        raise RuntimeError("Scenario Delta write is incomplete.")
    summary_schema = StructType([
        StructField("run_id", StringType(), False),
        StructField("baseline_release_id", StringType(), False),
        StructField("medicine_id", StringType(), False),
        StructField("selected", BooleanType(), False),
        StructField("baseline_deficit_days", LongType(), False),
        StructField("scenario_deficit_days", LongType(), False),
        StructField("baseline_peak_unmet_units", DoubleType(), False),
        StructField("scenario_peak_unmet_units", DoubleType(), False),
    ])
    summaries = [dict(run_id=run_id, baseline_release_id=request["baselineReleaseId"],
                      medicine_id=item["medicineId"], selected=item["selected"],
                      baseline_deficit_days=item["baselineDeficitDays"],
                      scenario_deficit_days=item["scenarioDeficitDays"],
                      baseline_peak_unmet_units=float(item["baselinePeakUnmetUnits"]),
                      scenario_peak_unmet_units=float(item["scenarioPeakUnmetUnits"]))
                 for item in result["medicines"]]
    (spark.createDataFrame(summaries, schema=summary_schema).write.format("delta").mode("overwrite")
     .partitionBy("run_id").option("replaceWhere", f"run_id = '{run_id}'").saveAsTable("sg_simulation_summary"))
    if spark.table("sg_simulation_summary").where(f"run_id = '{run_id}'").count() != len(summaries):
        raise RuntimeError("Scenario summary Delta write is incomplete.")
    payload = canonical(result)
    response = blob("PUT", prefix + "result.json", payload, expected=(201, 409, 412))
    readback = blob("GET", prefix + "result.json").content
    if readback != payload:
        raise RuntimeError("Immutable scenario result differs from the computed output.")
    manifest = dict(runId=run_id, baselineReleaseId=request["baselineReleaseId"],
                    baselineSha256=request["baselineSha256"], engineVersion=ENGINE_VERSION,
                    sha256=sha256(payload).hexdigest(), bytes=len(payload), dailyRows=len(rows),
                    sourceKind="fabric-what-if", completedAt=datetime.now(timezone.utc).isoformat())
    notebookutils.fs.put(f"Files/simulations/{run_id}/validation.json", canonical(manifest).decode(), True)
    notebookutils.notebook.exit(json.dumps(manifest))


if "spark" in globals():
    run_scenario_notebook()
