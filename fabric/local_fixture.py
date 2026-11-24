"""Write an explicit local-only full dataset for Development+Replay; never uploads."""

import argparse
from datetime import datetime, timezone
from hashlib import sha256
from pathlib import Path

from scenario import Config, canonical, generate, validate_outlook_demo


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output-dir", required=True)
    parser.add_argument("--as-of", default=datetime.now(timezone.utc).date().isoformat())
    parser.add_argument("--snapshot-at")
    parser.add_argument("--outlook-demo", action="store_true", help="Generate the in-stock, future-risk assessment scenario.")
    args = parser.parse_args()
    folder = Path(args.output_dir)
    folder.mkdir(parents=True, exist_ok=True)
    source = Path(__file__).with_name("scenario.py").read_bytes()
    wrapper = Path(__file__).with_name("notebook.py").read_bytes()
    source_hash = sha256(source+b"\n"+wrapper+(b"\noutlook-demo" if args.outlook_demo else b"")).hexdigest()
    _, release = generate(Config(args.as_of, source_hash, snapshot_at=args.snapshot_at), outlook_demo=args.outlook_demo)
    if args.outlook_demo:
        validate_outlook_demo(release)
    release.update(publishedAt=datetime.now(timezone.utc).isoformat(),
                   workspaceId="11111111-1111-1111-1111-111111111111",
                   lakehouseId="22222222-2222-2222-2222-222222222222")
    payload = canonical(release)
    name = f"release-{release['releaseId']}.json"
    (folder/name).write_bytes(payload)
    manifest = dict(schemaVersion=release["schemaVersion"], sourceKind=release["sourceKind"],
                    releaseId=release["releaseId"], blobName=name, sha256=sha256(payload).hexdigest(),
                    asOf=release["asOf"], sourceHash=source_hash, publishedAt=release["publishedAt"],
                    workspaceId=release["workspaceId"], lakehouseId=release["lakehouseId"],
                    runMode="full", servingBytes=len(payload), rowCounts=release["rowCounts"],
                    privateReadWriteVerified=True)
    # This synthetic manifest flag exercises the reader contract, not a cloud connectivity attestation.
    (folder/"latest.json").write_bytes(canonical(manifest))
    print(f"Local synthetic fixture written to {folder.resolve()}; no Fabric execution or network call.")


if __name__ == "__main__":
    main()
