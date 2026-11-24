"""Reproducible fictional operations; no patients, business feeds or clinical model."""

from collections import defaultdict
from dataclasses import asdict, dataclass
from datetime import date, datetime, timedelta
from hashlib import sha256
import json
import math
import random
import re


GENERATOR_VERSION = "2.1.0"
REGIONS = ("Northern Norway", "Central Norway", "Western Norway", "Eastern Norway", "Southern Norway")
BASE_PRODUCTS = (
    ("MED-1042", "Amoxicillin", "500 mg", "capsule", "oral", 40),
    ("MED-2057", "Paracetamol", "500 mg", "tablet", "oral", 60),
    ("MED-3178", "Salbutamol", "100 micrograms/dose", "inhaler", "inhaled", 15),
    ("MED-4289", "Metformin", "500 mg", "tablet", "oral", 80),
    ("MED-5391", "Insulin glargine", "100 units/mL", "prefilled pen", "subcutaneous", 8),
    ("MED-6402", "Apixaban", "5 mg", "tablet", "oral", 60),
)
ADDITIONAL_PRODUCTS = (
    ("Atorvastatin", "20 mg", "tablet", "oral"),
    ("Omeprazole", "20 mg", "capsule", "oral"),
    ("Amlodipine", "5 mg", "tablet", "oral"),
    ("Ramipril", "5 mg", "capsule", "oral"),
    ("Losartan", "50 mg", "tablet", "oral"),
    ("Bisoprolol", "5 mg", "tablet", "oral"),
    ("Furosemide", "40 mg", "tablet", "oral"),
    ("Spironolactone", "25 mg", "tablet", "oral"),
    ("Levothyroxine", "50 micrograms", "tablet", "oral"),
    ("Sertraline", "50 mg", "tablet", "oral"),
    ("Citalopram", "20 mg", "tablet", "oral"),
    ("Mirtazapine", "15 mg", "tablet", "oral"),
    ("Gabapentin", "300 mg", "capsule", "oral"),
    ("Pregabalin", "75 mg", "capsule", "oral"),
    ("Levetiracetam", "500 mg", "tablet", "oral"),
    ("Lamotrigine", "100 mg", "tablet", "oral"),
    ("Allopurinol", "100 mg", "tablet", "oral"),
    ("Colchicine", "500 micrograms", "tablet", "oral"),
    ("Prednisolone", "5 mg", "tablet", "oral"),
    ("Doxycycline", "100 mg", "capsule", "oral"),
    ("Flucloxacillin", "500 mg", "capsule", "oral"),
    ("Clarithromycin", "500 mg", "tablet", "oral"),
    ("Metronidazole", "400 mg", "tablet", "oral"),
    ("Nitrofurantoin", "100 mg", "capsule", "oral"),
    ("Trimethoprim", "200 mg", "tablet", "oral"),
    ("Cefalexin", "500 mg", "capsule", "oral"),
    ("Clopidogrel", "75 mg", "tablet", "oral"),
    ("Aspirin", "75 mg", "tablet", "oral"),
    ("Rivaroxaban", "20 mg", "tablet", "oral"),
    ("Warfarin", "3 mg", "tablet", "oral"),
    ("Gliclazide", "80 mg", "tablet", "oral"),
    ("Sitagliptin", "100 mg", "tablet", "oral"),
    ("Empagliflozin", "10 mg", "tablet", "oral"),
    ("Budesonide", "200 micrograms/dose", "inhaler", "inhaled"),
    ("Tiotropium", "18 micrograms", "inhalation capsule", "inhaled"),
    ("Montelukast", "10 mg", "tablet", "oral"),
    ("Cetirizine", "10 mg", "tablet", "oral"),
    ("Loratadine", "10 mg", "tablet", "oral"),
    ("Ondansetron", "4 mg", "tablet", "oral"),
    ("Loperamide", "2 mg", "capsule", "oral"),
    ("Tamsulosin", "400 micrograms", "capsule", "oral"),
    ("Finasteride", "5 mg", "tablet", "oral"),
    ("Alendronic acid", "70 mg", "tablet", "oral"),
    ("Folic acid", "5 mg", "tablet", "oral"),
)


@dataclass(frozen=True)
class Config:
    as_of: str
    source_hash: str
    products: int = 50
    sites: int = 10
    suppliers: int = 5
    days: int = 1095
    seed: int = 246494
    snapshot_at: str | None = None

    def __post_init__(self):
        date.fromisoformat(self.as_of)
        if self.snapshot_at is not None:
            snapshot = datetime.fromisoformat(self.snapshot_at.replace("Z", "+00:00"))
            if snapshot.tzinfo is None or snapshot.utcoffset() != timedelta(0) or snapshot.date().isoformat() != self.as_of:
                raise ValueError("Snapshot time must be UTC and match the generated observation day.")
        if not re.fullmatch("[0-9a-f]{64}", self.source_hash):
            raise ValueError("A SHA-256 generator source hash is required.")
        if not (1 <= self.products <= 50 and 1 <= self.sites <= 10 and 1 <= self.suppliers <= 5):
            raise ValueError("Dataset dimensions exceed the approved scope.")
        if not 90 <= self.days <= 1095:
            raise ValueError("History must contain 90-1095 days.")

    @property
    def release_id(self):
        value = {"config": self.as_dict(), "generator": GENERATOR_VERSION}
        return "sg-" + sha256(canonical(value)).hexdigest()[:24]

    def as_dict(self):
        value = asdict(self)
        if self.snapshot_at is None:
            value.pop("snapshot_at")
        return value

    @property
    def snapshot_time(self):
        return self.snapshot_at or f"{self.as_of}T00:00:00Z"


def canonical(value):
    return json.dumps(value, sort_keys=True, separators=(",", ":"), allow_nan=False).encode("utf-8")


def catalogue(count=50):
    rows = list(BASE_PRODUCTS)
    rows.extend((f"MED-{7000+i}", *p, 20 + i % 7 * 5) for i, p in enumerate(ADDITIONAL_PRODUCTS))
    return [
        dict(zip(("medicine_id", "name", "strength", "formulation", "route", "base_daily_demand"), row),
             unit=row[3], provenance="generated-scenario-product-definition")
        for row in rows[:count]
    ]


def _rng(seed, *parts):
    return random.Random(int(sha256(canonical([seed, *parts])).hexdigest()[:16], 16))


def _prediction(values, count, horizon):
    if not count or horizon < 1:
        raise ValueError("Prediction needs past observations and a positive horizon.")
    recent = sum(values[max(0, count-8):count]) / min(8, count)
    if count >= 60 and horizon <= 26:
        prior = sum(values[count-60:count-52]) / 8
        return max(0.0, values[count+horizon-53] * recent / max(1.0, prior))
    return recent


def _observed_lead_days(totals):
    return math.ceil(totals[0]/totals[1]) if totals[1] else 0


def prospective_signals(product_index, on_hand, history, as_of):
    values = [week["demand"] for week in history]
    timestamp = lambda day: f"{day}T00:00:00Z"
    if product_index < 35:
        return []
    if product_index < 45:
        daily = sum(_prediction(values, len(values), w) for w in range(1, 9))/56
        start = max(1, min(42, round(49-on_hand/max(1.0, daily))))
        kind, description, multiplier = ("manufacturer-notice",
            "Synthetic manufacturer notice: replenishment stops during a planned production interruption.", 1.0)
    elif product_index < 48:
        start = 1
        kind, description, multiplier = ("supply-and-demand-notice",
            "Synthetic supplier disruption and demand alert: replenishment stops and demand doubles.", 2.0)
    else:
        start = -45
        kind, description, multiplier = ("ongoing-shortage",
            "Synthetic supplier notification: the existing supply interruption remains unresolved.", 1.0)
    return [dict(id=f"signal-{product_index}", kind=kind, summary=description,
                 knownAt=timestamp(as_of-timedelta(days=1)),
                 effectiveFrom=timestamp(as_of+timedelta(days=start)),
                 effectiveUntil=timestamp(as_of+timedelta(days=182)),
                 receiptFactor=0.0, demandMultiplier=multiplier)]


DEMO_DELIVERY_WEEKS = (2, 7, 12, 17, 22)
DEMO_MISSED_DELIVERIES = {"Warfarin": 7, "Budesonide": 12, "Cetirizine": 17, "Finasteride": 22}


def outlook(history, on_hand, daily_demand, receipt_factor, as_of, signals=None, *, demo_deliveries=False):
    values = [x["demand"] for x in history]
    backtests = []
    for horizon in (6, 8):
        errors = baseline = actuals = 0.0
        origins = 0
        for count in range(12, len(values)-horizon+1):
            actual = values[count+horizon-1]
            errors += abs(actual - _prediction(values, count, horizon))
            baseline += abs(actual - values[count-1])
            actuals += actual
            origins += 1
        if origins and actuals:
            backtests.append(dict(horizonWeeks=horizon, origins=origins,
                                  modelWape=round(100*errors/actuals, 2),
                                  baselineWape=round(100*baseline/actuals, 2)))
    residuals = [values[i] - _prediction(values, i, 1) for i in range(12, len(values))]
    scale = math.sqrt(sum(x*x for x in residuals)/max(1, len(residuals)))
    stock = low_stock = high_stock = float(on_hand)
    forecast = []
    weekly_demand = [_prediction(values, len(values), week) for week in range(1, 27)]
    for week, base_demand in enumerate(weekly_demand, 1):
        demand_factor = receipt_fraction = 0.0
        for day in range((week-1)*7+1, week*7+1):
            current = as_of+timedelta(days=day)
            active = [s for s in signals or []
                      if date.fromisoformat(s["knownAt"][:10]) <= as_of
                      and date.fromisoformat(s["effectiveFrom"][:10]) <= current
                      <= date.fromisoformat(s["effectiveUntil"][:10])]
            demand_factor += math.prod(s["demandMultiplier"] for s in active)/7
            receipt_fraction += math.prod(s["receiptFactor"] for s in active)/7
        demand = round(base_demand*demand_factor, 2)
        spread = max(demand*0.12, 1.96*scale*math.sqrt(week)*demand_factor)
        low, high = round(max(0.0, demand-spread), 2), round(demand+spread, 2)
        if demo_deliveries:
            receipts = 0
            if week == 1 and stock <= demand:
                # The initial schedule includes a top-up if stock cannot bridge to week two.
                receipts = math.ceil(demand + weekly_demand[1] / 2 - stock)
            elif week in DEMO_DELIVERY_WEEKS and receipt_fraction > 0:
                # Cover usage through the next due week, plus half a week of buffer.
                next_due = min(week + 5, 26)
                target = sum(weekly_demand[week-1:next_due])
                if next_due < 26:
                    target += weekly_demand[next_due] / 2
                receipts = math.ceil(max(0, target-stock) * receipt_fraction)
        else:
            receipts = (round(daily_demand*7*receipt_factor) if signals is None
                        else round(base_demand*1.03*receipt_fraction))
        stock += receipts-demand
        low_stock += receipts-high
        high_stock += receipts-low
        forecast.append(dict(week=week, weekEnding=f"{as_of+timedelta(days=7*week)}T00:00:00Z",
                             demand=demand, demandLow=low, demandHigh=high, plannedReceipts=receipts,
                             netStock=round(stock, 2), stockLow=round(low_stock, 2), stockHigh=round(high_stock, 2)))
    return dict(method="Seasonal demand + planned delivery batches" if demo_deliveries
                else "Seasonal demand + dated known-signal supply balance" if signals is not None
                else "Seasonal historical demand baseline + conditional reorder-policy stock balance",
                asOf=f"{as_of}T00:00:00Z", history=history, forecast=forecast, backtests=backtests,
                weeklyTrend=round(values[-1]-values[-2], 2),
                limitations="Generated scenario history, not business inventory or clinical validation. "
                "One unit is the coded formulation, not a dose or interchangeable pack. "
                "Forecasts use only observations available at each origin. "
                + ("Receipts use illustrative delivery batches, not confirmed future deliveries. " if demo_deliveries
                   else "Receipts assume continuing reorder policy at recent fulfilment/current eligible-supply levels, not confirmed future deliveries. ") +
                "Historical lead days are units-weighted actual receipt delays rounded up; zero means no receipts. "
                "Demand bands and cumulative stock envelopes are not calibrated probabilities. "
                "Rolling-origin WAPE on generated data does not establish real-world accuracy.")


def generate(config, *, outlook_demo=False):
    as_of = date.fromisoformat(config.as_of)
    first = as_of-timedelta(days=config.days)
    products = catalogue(config.products)
    sites = [dict(site_id=f"SITE-{i+1:02}", name=f"Fictional supply site {i+1:02}",
                  region=REGIONS[i % len(REGIONS)], demand_factor=round(0.6+i*0.08, 2))
             for i in range(config.sites)]
    suppliers = [dict(supplier_id=f"SUP-{i+1:02}", name=f"Fictional supplier {i+1:02}")
                 for i in range(config.suppliers)]
    tables = {name: [] for name in ("inventory_daily", "demand_daily", "supplier_daily",
                                     "orders", "receipts", "scenario_events", "weekly_demand",
                                     "forecast_weekly", "forecast_evaluation", "risk_by_site", "supplier_performance",
                                     "supply_signals", "planned_receipts")}
    tables.update(products=products, sites=sites, suppliers=suppliers)
    medicines = []
    for pi, product in enumerate(products):
        mid = product["medicine_id"]
        streams = [_rng(config.seed, mid, s["site_id"]) for s in sites]
        stock = [round(product["base_daily_demand"]*s["demand_factor"]*24) for s in sites]
        supplier_stock = [round(product["base_daily_demand"]*config.sites*8/config.suppliers)]*config.suppliers
        supplier_availability = [[] for _ in suppliers]
        receipt_start = len(tables["receipts"])
        histories = [[] for _ in sites]
        open_orders = []
        product_orders = []
        demand_tail = [[] for _ in sites]
        site_shipments = [defaultdict(int) for _ in sites]
        recent_fulfilled = recent_requested = 0
        latest_supplier = []
        for day_index in range(config.days):
            day = first+timedelta(days=day_index)
            observed_at = f"{day}T23:59:00Z"
            # Ground-truth interruption labels are kept out of the forecasting inputs.
            historical_shortage = not outlook_demo and pi >= 48
            interrupted = (historical_shortage and day >= as_of-timedelta(days=45) or
                           pi % 11 == 0 and as_of-timedelta(days=80) <= day < as_of-timedelta(days=50))
            delayed = pi % 11 == 3 and as_of-timedelta(days=100) <= day < as_of-timedelta(days=86)
            if (day == max(first, as_of-timedelta(days=80)) and pi % 11 == 0 or
                    day == max(first, as_of-timedelta(days=45)) and historical_shortage):
                tables["scenario_events"].append(dict(medicine_id=mid, event_date=str(day),
                    event_type="generated-supplier-interruption", restricted_training_label=True))
            received = [0]*config.sites
            latest_supplier = []
            for si, supplier in enumerate(suppliers):
                opening = supplier_stock[si]
                target = round(product["base_daily_demand"]*sum(s["demand_factor"] for s in sites)*10/config.suppliers)
                production = 0 if interrupted else max(0, target-opening)
                supplier_stock[si] += production
                shipped = 0
                for order in open_orders:
                    if order["supplier_id"] != supplier["supplier_id"] or order["expected_date"] > str(day):
                        continue
                    if interrupted or (delayed and day.weekday() != 1):
                        continue
                    outstanding = order["ordered_units"]-order["received_units"]
                    quantity = min(outstanding, supplier_stock[si], max(1, target//3) if delayed else outstanding)
                    if quantity:
                        supplier_stock[si] -= quantity
                        shipped += quantity
                        site_index = order["_site_index"]
                        received[site_index] += quantity
                        site_shipments[site_index][day] += quantity
                        order["received_units"] += quantity
                        order["last_receipt_date"] = str(day)
                        tables["receipts"].append(dict(receipt_id=f"{order['order_id']}-{order['received_units']}",
                            order_id=order["order_id"], medicine_id=mid, site_id=sites[site_index]["site_id"],
                            supplier_id=supplier["supplier_id"], receipt_date=str(day), units=quantity))
                incompatible = si == config.suppliers-1 and pi % 9 == 2 and config.suppliers > 1
                stale = si == config.suppliers-1 and pi % 7 == 1 and day >= as_of-timedelta(days=4)
                available = 0 if interrupted else supplier_stock[si]
                row = dict(medicine_id=mid, supplier_id=supplier["supplier_id"], observation_date=str(day),
                    opening_units=opening, manufactured_units=production, shipped_units=shipped,
                    closing_units=supplier_stock[si],
                    available_units=supplier_availability[si][-4] if stale else available,
                    lead_days=14 if delayed else 5+si, compatible=not incompatible,
                    observed_at=f"{day-timedelta(days=4) if stale else day}T23:59:00Z")
                tables["supplier_daily"].append(row)
                supplier_availability[si].append(available)
                latest_supplier.append(row)
            open_orders = [o for o in open_orders if o["received_units"] < o["ordered_units"]]
            for ti, site in enumerate(sites):
                seasonal = 1+0.22*math.cos(2*math.pi*(day.timetuple().tm_yday-15)/365.25)
                weekday = 0.8 if day.weekday() >= 5 else 1.08
                expected = product["base_daily_demand"]*site["demand_factor"]*seasonal*weekday
                requested = max(1, round(streams[ti].gauss(expected, max(1, expected*0.12))))
                opening = stock[ti]
                fulfilled = min(opening+received[ti], requested)
                stock[ti] = opening+received[ti]-fulfilled
                histories[ti].append((day, requested, received[ti], fulfilled))
                demand_tail[ti].append(requested)
                tables["inventory_daily"].append(dict(medicine_id=mid, site_id=site["site_id"],
                    observation_date=str(day), opening_units=opening, received_units=received[ti],
                    fulfilled_units=fulfilled, closing_units=stock[ti]))
                tables["demand_daily"].append(dict(medicine_id=mid, site_id=site["site_id"],
                    observation_date=str(day), requested_units=requested, fulfilled_units=fulfilled,
                    unmet_units=requested-fulfilled))
                if day >= as_of-timedelta(days=90):
                    recent_fulfilled += fulfilled
                    recent_requested += requested
                outstanding = sum(o["ordered_units"]-o["received_units"] for o in open_orders if o["_site_index"] == ti)
                rate = sum(demand_tail[ti][-28:])/min(28, len(demand_tail[ti]))
                if stock[ti]+outstanding < rate*14:
                    eligible = [i for i in range(config.suppliers)
                                if not (i == config.suppliers-1 and pi % 9 == 2 and config.suppliers > 1)]
                    si = eligible[(ti+day_index) % len(eligible)]
                    units = max(1, round(rate*28-stock[ti]-outstanding))
                    order = dict(order_id=f"{mid}-{site['site_id']}-{day_index:04}",
                        medicine_id=mid, site_id=site["site_id"], supplier_id=suppliers[si]["supplier_id"],
                        ordered_date=str(day), expected_date=str(day+timedelta(days=5+si)),
                        ordered_units=units, received_units=0, last_receipt_date="", _site_index=ti)
                    product_orders.append(order)
                    open_orders.append(order)
        for order in product_orders:
            order.pop("_site_index")
            order["status"] = ("received" if order["received_units"] == order["ordered_units"]
                               else "overdue" if order["expected_date"] < config.as_of else "pending")
        tables["orders"].extend(product_orders)
        candidates = []
        for supplier, row in zip(suppliers, latest_supplier):
            age = (as_of-date.fromisoformat(row["observed_at"][:10])).days
            eligible = row["compatible"] and age <= 1 and row["available_units"] > 0
            reason = ("Product strength, formulation or route is incompatible." if not row["compatible"]
                      else "Supplier evidence is stale." if age > 1
                      else "No available units." if not row["available_units"] else "Fresh compatible stock.")
            candidates.append(dict(id=supplier["supplier_id"], supplier=supplier["name"], productCode=mid,
                strength=product["strength"] if row["compatible"] else "different strength",
                formulation=product["formulation"], route=product["route"],
                availableUnits=row["available_units"], leadDays=row["lead_days"],
                observedAt=row["observed_at"], eligible=eligible, reason=reason))
        receipt_factor = recent_fulfilled/max(1, recent_requested)
        if not any(c["eligible"] for c in candidates):
            receipt_factor = 0
        aggregate = defaultdict(lambda: [0, 0])
        aggregate_leads = defaultdict(lambda: [0, 0])
        observed_leads = defaultdict(lambda: [0, 0])
        order_dates = {o["order_id"]: date.fromisoformat(o["ordered_date"]) for o in product_orders}
        for receipt in tables["receipts"][receipt_start:]:
            received_day = date.fromisoformat(receipt["receipt_date"])
            ending = received_day+timedelta(days=6-received_day.weekday())
            totals = observed_leads[(receipt["site_id"], ending)]
            totals[0] += receipt["units"]*(received_day-order_dates[receipt["order_id"]]).days
            totals[1] += receipt["units"]
        daily_rates = []
        regional = defaultdict(int)
        site_inputs = []
        for ti, site in enumerate(sites):
            weekly = defaultdict(lambda: [0, 0])
            for day, requested, received, fulfilled in histories[ti]:
                ending = day+timedelta(days=6-day.weekday())
                weekly[ending][0] += requested
                weekly[ending][1] += received
            complete = [(d, v) for d, v in sorted(weekly.items()) if d-timedelta(days=6) >= first and d < as_of]
            for ending, (demand, receipts) in complete:
                aggregate[ending][0] += demand
                aggregate[ending][1] += receipts
                lead = observed_leads[(site["site_id"], ending)]
                aggregate_leads[ending][0] += lead[0]
                aggregate_leads[ending][1] += lead[1]
                tables["weekly_demand"].append(dict(medicine_id=mid, site_id=site["site_id"],
                    week_ending=str(ending), demand_units=demand, received_units=receipts,
                    receipt_lead_unit_days=lead[0], receipt_lead_units=lead[1]))
            rate = round(sum(demand_tail[ti][-28:])/28, 4)
            daily_rates.append(rate)
            cover = round(stock[ti]/max(0.0001, rate), 2)
            tables["risk_by_site"].append(dict(medicine_id=mid, site_id=site["site_id"], region=site["region"],
                as_of=config.snapshot_at or config.as_of, on_hand=stock[ti], daily_demand=rate, days_cover=cover,
                risk="critical" if cover <= 3 else "warning" if cover <= 7 else "normal",
                unmet_last_28_days=sum(requested-fulfilled for _, requested, _, fulfilled in histories[ti][-28:])))
            weekly_history = [dict(weekEnding=f"{d}T00:00:00Z", demand=v[0],
                                   receivedUnits=v[1],
                                   supplierLeadDays=_observed_lead_days(observed_leads[(site["site_id"], d)]))
                              for d, v in complete]
            site_inputs.append((site, stock[ti], rate, weekly_history))
        history = [dict(weekEnding=f"{d}T00:00:00Z", demand=v[0], receivedUnits=v[1],
                        supplierLeadDays=_observed_lead_days(aggregate_leads[d]))
                   for d, v in sorted(aggregate.items())]
        product_info = {k: product[v] for k, v in
                        (("code", "medicine_id"), ("name", "name"), ("strength", "strength"),
                         ("formulation", "formulation"), ("route", "route"))}
        rate = round(sum(daily_rates), 4)
        missed_week = DEMO_MISSED_DELIVERIES.get(product_info["name"]) if outlook_demo else None
        if outlook_demo:
            start_day = (missed_week-1)*7+1 if missed_week else 0
            signals = [dict(id=f"signal-{pi}", kind="manufacturer-notice",
                summary="Synthetic manufacturer notice: a planned delivery will not arrive.",
                knownAt=f"{as_of}T00:00:00Z",
                effectiveFrom=f"{as_of+timedelta(days=start_day)}T00:00:00Z",
                effectiveUntil=f"{as_of+timedelta(days=start_day+6)}T00:00:00Z",
                receiptFactor=0.0, demandMultiplier=1.0)] if missed_week else []
        else:
            signals = prospective_signals(pi, sum(stock), history, as_of)
        medicine_outlook = outlook(history, sum(stock), rate, receipt_factor, as_of, signals,
                                   demo_deliveries=outlook_demo)
        if missed_week:
            eligible = next(c for c in candidates if c["eligible"])
            peak_gap = math.ceil(-min(w["netStock"] for w in medicine_outlook["forecast"]))
            eligible.update(availableUnits=max(eligible["availableUnits"], peak_gap),
                            quote=dict(currency="GBP", usualUnitPrice=10, offeredUnitPrice=13))
        medicine_outlook["asOf"] = config.snapshot_time
        if config.snapshot_at is not None:
            snapshot = datetime.fromisoformat(config.snapshot_at.replace("Z", "+00:00"))
            for week in medicine_outlook["forecast"]:
                week["weekEnding"] = (snapshot+timedelta(days=7*week["week"])).isoformat().replace("+00:00", "Z")
            for candidate in candidates:
                candidate["observedAt"] = config.snapshot_time
        for site, site_stock, site_rate, weekly_history in site_inputs:
            site_outlook = outlook(weekly_history, site_stock, site_rate, receipt_factor, as_of, signals,
                                   demo_deliveries=outlook_demo)
            regional[site["region"]] += max(0, math.ceil(-min(w["netStock"] for w in site_outlook["forecast"][:26 if outlook_demo else 8])))
            for row in site_outlook["forecast"]:
                tables["forecast_weekly"].append(dict(medicine_id=mid, site_id=site["site_id"],
                    forecast_origin=config.as_of, week=row["week"], week_ending=row["weekEnding"][:10],
                    demand_units=row["demand"], demand_low=row["demandLow"], demand_high=row["demandHigh"],
                    planned_receipts=row["plannedReceipts"], net_stock=row["netStock"],
                    stock_low=row["stockLow"], stock_high=row["stockHigh"]))
        planned = [dict(id=f"{mid}-plan-{w['week']}", expectedAt=w["weekEnding"],
                        units=w["plannedReceipts"], status="assumed", knownAt=f"{as_of}T00:00:00Z")
                   for w in medicine_outlook["forecast"] if w["plannedReceipts"] > 0]
        for signal in signals:
            tables["supply_signals"].append(dict(medicine_id=mid, signal_id=signal["id"], kind=signal["kind"],
                summary=signal["summary"], known_at=signal["knownAt"], effective_from=signal["effectiveFrom"],
                effective_until=signal["effectiveUntil"], receipt_factor=signal["receiptFactor"],
                demand_multiplier=signal["demandMultiplier"]))
        for receipt in planned:
            tables["planned_receipts"].append(dict(medicine_id=mid, receipt_id=receipt["id"],
                expected_at=receipt["expectedAt"], units=receipt["units"],
                status=receipt["status"], known_at=receipt["knownAt"]))
        for evaluation in medicine_outlook["backtests"]:
            tables["forecast_evaluation"].append(dict(medicine_id=mid,
                horizon_weeks=evaluation["horizonWeeks"], origins=evaluation["origins"],
                model_wape=evaluation["modelWape"], baseline_wape=evaluation["baselineWape"]))
        medicines.append(dict(id=mid, product=product_info, unit=product["unit"],
            stock=dict(onHand=sum(stock), dailyDemand=rate, daysCover=math.ceil(sum(stock)/rate),
                       observedAt=config.snapshot_time),
            outlook=medicine_outlook,
            planning=dict(signals=signals, receipts=planned, mitigationLeadDays=28,
                          mitigationLeadTimeBasis="Illustrative 28-day allowance for sourcing and authorised review; not a supplier commitment."),
            suppliers=candidates, regionalDemand=[dict(region=r, demand=v, allocated=0) for r, v in regional.items()]))
        for supplier in suppliers:
            orders = [o for o in product_orders if o["supplier_id"] == supplier["supplier_id"]]
            ordered = sum(o["ordered_units"] for o in orders)
            tables["supplier_performance"].append(dict(medicine_id=mid, supplier_id=supplier["supplier_id"],
                ordered_units=ordered, received_units=sum(o["received_units"] for o in orders),
                overdue_orders=sum(o["status"] == "overdue" for o in orders)))
    release_id = config.release_id
    for rows in tables.values():
        for row in rows:
            row["release_id"] = release_id
    result = dict(schemaVersion=2, releaseId=config.release_id, generatorVersion=GENERATOR_VERSION,
                  sourceHash=config.source_hash, config=config.as_dict(), sourceKind="fabric-scenario",
                  asOf=config.snapshot_time, medicines=medicines,
                  rowCounts={k: len(v) for k, v in tables.items()})
    validate(tables, result, config)
    return tables, result


def validate_outlook_demo(serving):
    medicines = serving["medicines"]
    gaps = {medicine["product"]["name"]: week for medicine in medicines if (week := next(
        (w for w in medicine["outlook"]["forecast"] if w["netStock"] <= 0), None))}
    if len(medicines) != 50 or any(
            m["stock"]["onHand"] <= 0 or len(m["outlook"]["forecast"]) != 26
            for m in medicines) or gaps.keys() != DEMO_MISSED_DELIVERIES.keys() or any(
                w["week"] <= 5 for w in gaps.values()):
        raise ValueError(f"Outlook demo requires 50 medicines in stock and four specified first gaps after week five: {[(name, week['week']) for name, week in gaps.items()]}.")
    if not all(any(low <= w["week"] <= high for w in gaps.values())
               for low, high in ((6, 8), (9, 17), (18, 26))):
        raise ValueError("Outlook demo gaps must be distributed across all three future windows.")
    for medicine in medicines:
        forecast = medicine["outlook"]["forecast"]
        if not any(w["plannedReceipts"] > w["demand"] for w in forecast) or not any(
                w["plannedReceipts"] == 0 and w["demand"] > 0 for w in forecast):
            raise ValueError(f"No visible consumption and replenishment cycle for {medicine['id']}.")
        if gap := next((w for w in forecast if w["netStock"] <= 0), None):
            peak_deficit = -min(w["netStock"] for w in forecast)
            if not any(c["eligible"] and c["availableUnits"] >= peak_deficit and
                       c["leadDays"] < (gap["week"] - 1) * 7 and
                       (q := c.get("quote")) and q["offeredUnitPrice"] > q["usualUnitPrice"]
                       for c in medicine["suppliers"]):
                raise ValueError(f"No viable premium quote for {medicine['id']}.")


def validate(tables, serving, config):
    expected = config.products*config.sites*config.days
    if len(tables["inventory_daily"]) != expected or len(tables["demand_daily"]) != expected:
        raise ValueError("Incomplete daily product/site coverage.")
    if len(tables["supplier_daily"]) != config.products*config.suppliers*config.days:
        raise ValueError("Incomplete supplier coverage.")
    last = {}
    seen = set()
    receipt_totals = defaultdict(int)
    site_receipts = defaultdict(int)
    supplier_shipments = defaultdict(int)
    for receipt in tables["receipts"]:
        if receipt["units"] <= 0:
            raise ValueError("Receipt units must be positive.")
        receipt_totals[receipt["order_id"]] += receipt["units"]
        site_receipts[(receipt["medicine_id"], receipt["site_id"], receipt["receipt_date"])] += receipt["units"]
        supplier_shipments[(receipt["medicine_id"], receipt["supplier_id"], receipt["receipt_date"])] += receipt["units"]
    for order in tables["orders"]:
        if not 0 <= order["received_units"] <= order["ordered_units"]:
            raise ValueError("Order received units exceed ordered units.")
        if receipt_totals[order["order_id"]] != order["received_units"]:
            raise ValueError("Receipts do not reconcile to the order.")
    for row, demand in zip(tables["inventory_daily"], tables["demand_daily"]):
        key = (row["medicine_id"], row["site_id"])
        identity = (*key, row["observation_date"])
        if identity in seen or identity != (demand["medicine_id"], demand["site_id"], demand["observation_date"]):
            raise ValueError("Duplicate or mismatched daily observation.")
        seen.add(identity)
        if site_receipts[identity] != row["received_units"] or row["fulfilled_units"] != demand["fulfilled_units"]:
            raise ValueError("Inventory does not reconcile to receipts/demand.")
        if key in last and last[key] != row["opening_units"]:
            raise ValueError("Inventory continuity failed.")
        last[key] = row["closing_units"]
        if row["closing_units"] != row["opening_units"]+row["received_units"]-row["fulfilled_units"]:
            raise ValueError("Inventory conservation failed.")
        if row["closing_units"] < 0 or demand["requested_units"] != demand["fulfilled_units"]+demand["unmet_units"]:
            raise ValueError("Demand fulfilment conservation failed.")
    for row in tables["supplier_daily"]:
        if supplier_shipments[(row["medicine_id"], row["supplier_id"], row["observation_date"])] != row["shipped_units"]:
            raise ValueError("Supplier shipments do not reconcile to receipts.")
        if row["opening_units"]+row["manufactured_units"]-row["shipped_units"] != row["closing_units"]:
            raise ValueError("Supplier inventory conservation failed.")
    if len(tables["forecast_weekly"]) != config.products*config.sites*26:
        raise ValueError("Incomplete 26-week forecast coverage.")
    if len(serving["medicines"]) != config.products or len({p["medicine_id"] for p in tables["products"]}) != config.products:
        raise ValueError("Product catalogue is incomplete or duplicated.")
    if serving["schemaVersion"] != 2 or len(tables) != 16:
        raise ValueError("Prospective publication schema is incomplete.")
    for medicine in serving["medicines"]:
        planning = medicine["planning"]
        if any(s["knownAt"] > serving["asOf"] or s["effectiveUntil"] < s["effectiveFrom"]
               for s in planning["signals"]):
            raise ValueError("Forecast signal was not known at the observation origin.")
        balance = medicine["stock"]["onHand"]
        for week in medicine["outlook"]["forecast"]:
            balance += week["plannedReceipts"]-week["demand"]
            if abs(balance-week["netStock"]) > 0.15:
                raise ValueError("Forecast supply conservation failed.")
            receipts = sum(r["units"] for r in planning["receipts"] if r["expectedAt"] == week["weekEnding"])
            if receipts != week["plannedReceipts"]:
                raise ValueError("Dated receipt evidence does not reconcile to the forecast.")
        recorded = [r for r in tables["planned_receipts"] if r["medicine_id"] == medicine["id"]]
        if sum(r["units"] for r in recorded) != sum(r["units"] for r in planning["receipts"]):
            raise ValueError("Serving receipt plan does not reconcile to the raw planning rows.")
