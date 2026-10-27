"""Fabric execution wrapper. The publisher places scenario.py in the preceding cell."""

import json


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
    from datetime import datetime, timezone
    from email.utils import format_datetime
    import notebookutils
    import requests
    from pyspark.sql.types import BooleanType, DoubleType, LongType, StringType, StructField, StructType

    if run_mode not in ("pilot", "full"):
        raise ValueError("Expected pilot or full run mode.")
    if storage_account != "stsglakedevdef4" or serving_container != "fabric-serving":
        raise ValueError("Publication target is outside the approved scope.")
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

    probe_name = "probe-"+sha256(canonical([workspace_id, as_of])).hexdigest()[:24]+".json"
    probe = canonical({"sourceKind": "generated-scenario-connectivity-probe", "workspaceId": workspace_id})
    blob("PUT", probe_name, probe, expected=(201,))
    if blob("GET", probe_name).content != probe:
        raise RuntimeError("Private write/read probe did not preserve content.")
    config = Config(as_of, source_hash, **({"products": 6, "sites": 2, "suppliers": 2, "days": 90}
                                         if run_mode == "pilot" else {}))
    tables, serving = generate(config)
    release_id = config.release_id
    actual_counts, delta_bytes = {}, {}
    for name, rows in tables.items():
        if not rows:
            continue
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
    serving.update(publishedAt=datetime.now(timezone.utc).isoformat(), workspaceId=workspace_id,
                   lakehouseId=lakehouse_id, rowCounts=actual_counts)
    payload = canonical(serving)
    payload_hash = sha256(payload).hexdigest()
    filename = f"release-{release_id}.json"
    response = blob("PUT", filename, payload, {"If-None-Match": "*"}, expected=(201, 409, 412))
    payload = select_immutable_payload(response, payload, lambda: blob("GET", filename).content)
    payload_hash = sha256(payload).hexdigest()
    serving = json.loads(payload)
    if sha256(blob("GET", filename).content).hexdigest() != payload_hash:
        raise RuntimeError("Published serving release hash verification failed.")
    manifest = dict(schemaVersion=1, sourceKind="fabric-scenario", releaseId=release_id,
                    blobName=filename, sha256=payload_hash, asOf=serving["asOf"],
                    sourceHash=source_hash,
                    publishedAt=serving["publishedAt"], workspaceId=workspace_id, lakehouseId=lakehouse_id,
                    runMode=run_mode, servingBytes=len(payload), rowCounts=actual_counts,
                    deltaDataBytesAllReleases=delta_bytes, privateStorageDns=addresses,
                    privateReadWriteVerified=True)
    notebookutils.fs.put(f"Files/releases/{release_id}/validation.json", canonical(manifest).decode(), True)
    if run_mode == "full":
        current = blob("GET", "latest.json", expected=(200, 404))
        if current.status_code == 200:
            old = current.json()
            if old["asOf"] > manifest["asOf"]:
                raise RuntimeError("Refusing to move the latest pointer backwards.")
            condition = {"If-Match": current.headers["ETag"]}
        else:
            condition = {"If-None-Match": "*"}
        blob("PUT", "latest.json", canonical(manifest), condition, expected=(201,))
        if blob("GET", "latest.json").json()["sha256"] != payload_hash:
            raise RuntimeError("Latest pointer verification failed.")
    notebookutils.notebook.exit(json.dumps(manifest))


if "spark" in globals():
    run_fabric()
