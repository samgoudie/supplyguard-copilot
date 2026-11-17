import type { SupplyCase, Workspace } from './contracts';

export const SHORTAGE_WARNING_WEEKS = 8;

export interface SummaryIssue {
  id: string;
  severity: 'critical' | 'warning';
  title: string;
  detail: string;
  medicineId: string;
  caseId?: string;
}

export interface SummaryAlert {
  medicineId: string;
  severity: SummaryIssue['severity'];
  primary: SummaryIssue;
  issues: SummaryIssue[];
}

export interface PreventionRow {
  medicineId: string;
  name: string;
  formulation: string;
  stock: number;
  daysCover: number;
  state: 'shortage' | 'forecast' | 'stable' | 'unknown';
  forecastComplete: boolean;
  week: number | null;
  shortfallAt: string | null;
  decisionBy: string | null;
  decisionUrgent: boolean;
  driver: string;
  confirmedReceipts: number | null;
  assumedReceipts: number | null;
}

export function buildOperationalSummary(workspace: Pick<Workspace, 'medicines' | 'cases'>, now = Date.now()) {
  const shortages = workspace.medicines.flatMap(medicine => {
    const first = medicine.outlook.forecast
      .filter(week => week.week > 0 && week.netStock <= 0)
      .sort((left, right) => left.week - right.week)[0];
    return first ? [{ medicineId: medicine.id, name: medicine.product.name, week: first.week, weekEnding: first.weekEnding }] : [];
  }).sort((left, right) => left.week - right.week || left.name.localeCompare(right.name));
  const shortageRisks = shortages.filter(shortage => shortage.week <= SHORTAGE_WARNING_WEEKS);
  const activeCases = workspace.cases.filter(item => !item.receipt && !['simulated', 'completed', 'rejected'].includes(item.status.toLowerCase()));
  const zeroStock = workspace.medicines.filter(medicine => medicine.stock.onHand <= 0);
  const criticalCases = activeCases.filter(item => item.criticality?.level.toLowerCase() === 'critical');
  const issues: SummaryIssue[] = zeroStock.map(medicine => ({
    id: `stock-${medicine.id}`,
    severity: 'critical',
    title: `${medicine.product.name}: no stock recorded`,
    detail: 'The current snapshot records no available units. Review the stock position and supply options.',
    medicineId: medicine.id,
  }));
  for (const item of criticalCases) {
    issues.push({
      id: `critical-${item.id}`,
      severity: 'critical',
      title: `${item.product.name}: critical case assessment`,
      detail: 'An unresolved case is already assessed as critical under the existing operational rules. Review its findings.',
      medicineId: item.product.code,
      caseId: item.id,
    });
  }
  for (const shortage of shortageRisks) {
    issues.push({
      id: `shortage-${shortage.medicineId}`,
      severity: 'warning',
      title: `${shortage.name}: projected shortfall in week ${shortage.week}`,
      detail: 'Forecast usage exceeds stock and planned deliveries. Review the supply outlook and its assumptions.',
      medicineId: shortage.medicineId,
    });
  }
  for (const item of activeCases) {
    const detail = caseWarning(item, now);
    if (detail) issues.push({
      id: `case-${item.id}`,
      severity: 'warning',
      title: `${item.product.name}: case needs attention`,
      detail,
      medicineId: item.product.code,
      caseId: item.id,
    });
  }
  const missingForecasts = workspace.medicines.filter(medicine => {
    const forecast = medicine.outlook.forecast;
    return forecast.length !== 26 || new Set(forecast.map(week => week.week)).size !== 26 ||
      forecast.some(week => !Number.isInteger(week.week) || week.week < 1 || week.week > 26 || !Number.isFinite(week.netStock));
  });
  const missingIds = new Set(missingForecasts.map(medicine => medicine.id));
  const preventionRows = workspace.medicines.map<PreventionRow>(medicine => {
    const first = shortages.find(s => s.medicineId === medicine.id);
    const state = medicine.stock.onHand <= 0 ? 'shortage' : missingIds.has(medicine.id) ? 'unknown'
      : first ? 'forecast' : 'stable';
    const week = state === 'shortage' ? 0 : state === 'unknown' ? null : first?.week ?? null;
    const at = state === 'shortage' ? medicine.stock.observedAt : state === 'unknown' ? null : first?.weekEnding ?? null;
    const planning = medicine.planning;
    const signal = planning?.signals.find(s => Date.parse(s.knownAt) <= Date.parse(medicine.outlook.asOf) &&
      Date.parse(s.effectiveUntil) >= Date.parse(medicine.outlook.asOf) &&
      (!at || Date.parse(s.effectiveFrom) <= Date.parse(at)));
    const receipts = planning?.receipts.filter(r => Date.parse(r.knownAt) <= Date.parse(medicine.outlook.asOf) &&
      Date.parse(r.expectedAt) > Date.parse(medicine.outlook.asOf) &&
      Date.parse(r.expectedAt) <= Date.parse(medicine.outlook.asOf) + 56 * 86400000);
    return {
      medicineId: medicine.id, name: medicine.product.name,
      formulation: `${medicine.product.strength} · ${medicine.product.formulation}`,
      stock: medicine.stock.onHand, daysCover: medicine.stock.daysCover, state,
      forecastComplete: !missingIds.has(medicine.id), week, shortfallAt: at,
      decisionBy: at && planning ? new Date(Date.parse(at) - planning.mitigationLeadDays * 86400000).toISOString() : null,
      decisionUrgent: !!at && !!planning &&
        Date.parse(at) - planning.mitigationLeadDays * 86400000 <= Date.parse(medicine.outlook.asOf),
      driver: signal?.summary ?? (state === 'unknown' ? 'A complete forecast is not available.' : 'Demand versus conditional replenishment; no dated disruption notice.'),
      confirmedReceipts: receipts ? receipts.filter(r => r.status === 'confirmed').reduce((n, r) => n + r.units, 0) : null,
      assumedReceipts: receipts ? receipts.filter(r => r.status === 'assumed').reduce((n, r) => n + r.units, 0) : null,
    };
  }).sort((a, b) => {
    const priority = (row: PreventionRow) => row.state === 'unknown' ? -1 : row.week ?? 100;
    return priority(a) - priority(b) || a.name.localeCompare(b.name);
  });
  for (const medicine of missingForecasts) issues.push({
    id: `missing-${medicine.id}`,
    severity: 'warning',
    title: `${medicine.product.name}: forecast incomplete or unavailable`,
    detail: 'A complete 26-week forecast is not available. A shortage risk cannot be ruled out from this snapshot.',
    medicineId: medicine.id,
  });
  const pendingCases = activeCases.filter(item => item.status === 'awaitingApproval'
    && item.approval?.status === 'pending' && item.proposal && Date.parse(item.proposal.expiresAt) > now);
  const grouped = new Map<string, SummaryAlert>();
  for (const issue of issues) {
    const alert = grouped.get(issue.medicineId);
    if (alert) {
      alert.issues.push(issue);
    } else {
      grouped.set(issue.medicineId, { medicineId: issue.medicineId, severity: issue.severity, primary: issue, issues: [issue] });
    }
  }
  const alerts = [...grouped.values()];
  return {
    medicineCount: workspace.medicines.length,
    hasCompleteForecasts: workspace.medicines.length > 0 && missingForecasts.length === 0,
    shortageRisks,
    earliestShortage: shortages[0] ?? null,
    criticalCount: alerts.filter(alert => alert.severity === 'critical').length,
    warningCount: alerts.filter(alert => alert.severity === 'warning').length,
    attentionCases: activeCases,
    pendingCases,
    alerts,
    issues,
    preventionRows,
    existingShortages: preventionRows.filter(row => row.state === 'shortage').length,
    prospectiveWarnings: preventionRows.filter(row => row.state === 'forecast' && row.week !== null && row.week <= 8).length,
    earlyWarnings: preventionRows.filter(row => row.state === 'forecast' && row.week !== null && row.week >= 6 && row.week <= 8).length,
    unknownForecasts: missingForecasts.length,
  };
}

function caseWarning(item: SupplyCase, now: number): string | null {
  if (item.status === 'failed' || item.error) return 'The investigation failed or reported an error. Review the case before relying on its recommendation.';
  if (item.status === 'escalated') return 'No eligible supply option was found. The case requires manual review.';
  if (item.status === 'expired') return 'The approval window expired. Reassess the case before another decision.';
  if (item.proposal && (!Number.isFinite(Date.parse(item.proposal.expiresAt)) || Date.parse(item.proposal.expiresAt) <= now)) {
    return 'The proposal deadline has expired or cannot be confirmed. Do not rely on it as an executable recommendation.';
  }
  if (item.status === 'open' && item.activity.at(-1)?.kind === 'evidence') {
    return 'Stock evidence changed and the previous recommendation was invalidated. Run the assessment again.';
  }
  return null;
}

export type OperationalSummary = ReturnType<typeof buildOperationalSummary>;
