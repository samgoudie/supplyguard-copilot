"""Hypothetical forward-stock scenarios, never an epidemiological or clinical model."""

from datetime import datetime, timedelta, timezone
from decimal import Decimal
from hashlib import sha256
import json
import math
import re

ENGINE_VERSION = "1.0.0"
HORIZON_DAYS = 182


def canonical(value):
    return json.dumps(value, sort_keys=True, separators=(",", ":"), allow_nan=False).encode("utf-8")


def validate_request(request, baseline):
    if not re.fullmatch(r"[a-f0-9]{32}", request.get("runId", "")):
        raise ValueError("A canonical scenario run ID is required.")
    if request.get("preset") not in ("pandemic", "cyber-outage"):
        raise ValueError("Unknown scenario preset.")
    if not isinstance(request.get("name"), str) or not 1 <= len(request["name"].strip()) <= 80:
        raise ValueError("A scenario name of 1-80 characters is required.")
    if request.get("computeConsent") is not True:
        raise ValueError("Paid-compute confirmation is missing from this run.")
    if not re.fullmatch(r"[a-f0-9]{64}", request.get("baselineSha256", "")):
        raise ValueError("A baseline SHA-256 is required.")
    selected = request.get("medicineIds", [])
    known = {item["id"] for item in baseline["medicines"]}
    if not selected or len(selected) != len(set(selected)) or not set(selected) <= known:
        raise ValueError("Select known medicines exactly once.")
    limits = {"startDay": (1, 182), "durationDays": (1, 90),
              "demandIncreasePercent": (0, 300), "receiptReductionPercent": (0, 100)}
    for key, (low, high) in limits.items():
        value = request.get(key)
        if type(value) is not int or not low <= value <= high:
            raise ValueError(f"{key} must be an integer within {low}-{high}.")
    if request["startDay"] + request["durationDays"] - 1 > HORIZON_DAYS:
        raise ValueError("The disruption must finish within the 182-day forecast.")
    if request.get("recovery") not in ("lost", "catch-up"):
        raise ValueError("Choose whether disrupted deliveries are lost or caught up.")
    if (not re.fullmatch(r"sg-[a-f0-9]{24}", request.get("baselineReleaseId", "")) or
            request.get("baselineReleaseId") != baseline["releaseId"]):
        raise ValueError("Baseline release mismatch.")


def _quantity(value):
    if type(value) not in (int, float) or not math.isfinite(value) or value < 0:
        raise ValueError("Baseline demand, receipts and starting stock must be finite and non-negative.")
    return Decimal(str(value))


def _daily(weekly):
    # Six equal rounded shares and an exact remainder conserve every supplied weekly total.
    share = (weekly / 7).quantize(Decimal("0.0001"))
    return [share] * 6 + [weekly - 6 * share]


def simulate(baseline, request):
    validate_request(request, baseline)
    selected = set(request["medicineIds"])
    start = request["startDay"]
    stop = start + request["durationDays"]
    as_of = datetime.fromisoformat(baseline["asOf"].replace("Z", "+00:00"))
    if as_of.tzinfo is None:
        raise ValueError("Baseline observation time must include a timezone.")
    rows, products = [], []
    for item in baseline["medicines"]:
        weeks = sorted(item["outlook"]["forecast"], key=lambda week: week["week"])
        if [week["week"] for week in weeks] != list(range(1, 27)):
            raise ValueError("Each baseline medicine must have all 26 future weeks.")
        stock = _quantity(item["stock"]["onHand"])
        baseline_balance = scenario_balance = stock
        expected = stock
        first_baseline = first_scenario = 0 if stock <= 0 else None
        baseline_peak = scenario_peak = Decimal(0)
        baseline_days = scenario_days = 0
        delayed = Decimal(0)
        baseline_points, scenario_points = [float(stock)], [float(stock)]
        for wi, week in enumerate(weeks):
            demands = _daily(_quantity(week["demand"]))
            receipts = _daily(_quantity(week["plannedReceipts"]))
            expected += _quantity(week["plannedReceipts"]) - _quantity(week["demand"])
            if not math.isfinite(week["netStock"]) or abs(expected - Decimal(str(week["netStock"]))) > Decimal("0.03"):
                raise ValueError("Baseline weekly stock balance does not conserve inventory.")
            for di in range(7):
                day = wi * 7 + di + 1
                demand, received = demands[di], receipts[di]
                scenario_demand, scenario_received = demand, received
                affected = item["id"] in selected and start <= day < stop
                if affected:
                    scenario_demand = demand * (1 + Decimal(request["demandIncreasePercent"]) / 100)
                    reduction = received * Decimal(request["receiptReductionPercent"]) / 100
                    scenario_received -= reduction
                    if request["recovery"] == "catch-up":
                        delayed += reduction
                if item["id"] in selected and day == stop and request["recovery"] == "catch-up":
                    scenario_received += delayed
                    delayed = Decimal(0)
                baseline_balance += received - demand
                scenario_balance += scenario_received - scenario_demand
                if baseline_balance <= 0 and first_baseline is None:
                    first_baseline = day
                if scenario_balance <= 0 and first_scenario is None:
                    first_scenario = day
                baseline_peak = max(baseline_peak, -baseline_balance)
                scenario_peak = max(scenario_peak, -scenario_balance)
                baseline_days += baseline_balance < 0
                scenario_days += scenario_balance < 0
                baseline_points.append(round(float(baseline_balance), 4))
                scenario_points.append(round(float(scenario_balance), 4))
                rows.append(dict(run_id=request["runId"], baseline_release_id=baseline["releaseId"],
                    medicine_id=item["id"], day=day, date=(as_of + timedelta(days=day)).date().isoformat(),
                    baseline_demand=float(demand), scenario_demand=round(float(scenario_demand), 4),
                    baseline_receipts=float(received), scenario_receipts=round(float(scenario_received), 4),
                    baseline_balance=round(float(baseline_balance), 4),
                    scenario_balance=round(float(scenario_balance), 4)))
        products.append(dict(medicineId=item["id"], name=item["product"]["name"],
            selected=item["id"] in selected, baselineFirstShortfallDay=first_baseline,
            scenarioFirstShortfallDay=first_scenario, baselineDeficitDays=baseline_days,
            scenarioDeficitDays=scenario_days, baselinePeakUnmetUnits=round(float(baseline_peak), 4),
            scenarioPeakUnmetUnits=round(float(scenario_peak), 4),
            additionalEndUnmetUnits=round(float(max(Decimal(0), -scenario_balance) - max(Decimal(0), -baseline_balance)), 4),
            pendingCatchUpUnits=round(float(delayed), 4),
            baselineBalances=baseline_points, scenarioBalances=scenario_points))
    result = dict(schemaVersion=1, sourceKind="fabric-what-if", engineVersion=ENGINE_VERSION,
        runId=request["runId"], baselineReleaseId=baseline["releaseId"],
        baselineSha256=request["baselineSha256"], observedAt=baseline["asOf"],
        assumptions=request, horizonDays=HORIZON_DAYS, medicines=products,
        limitations=[
            "Hypothetical generated scenario; not epidemiology, a cyber-risk forecast or clinical guidance.",
            "Weekly baseline usage and receipts are distributed evenly by day; real delivery dates are unknown.",
            "Negative balance denotes cumulative unmet units, not physically negative stock.",
            "Catch-up assumes all disrupted receipts arrive the day after the event; lost receipts never return.",
            "An event ending on day 182 has no recovery day inside the modelled horizon.",
            "Medicine units are not clinically interchangeable; do not aggregate doses or infer patient impacts.",
            "Baseline data is pinned to this historical release; later publications do not alter this result.",
        ])
    return rows, result
