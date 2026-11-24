import { useState } from 'react';
import type { OperationalSummary, PreventionRow, SummaryIssue } from './operational-summary';
import { warningWindows } from './operational-summary';
import './prevention.css';

type Filter = 'priority' | 'future' | 'shortage' | 'unknown' | 'all';
const date = (value: string) => new Date(value).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric' });
const quantity = (value: number) => value.toLocaleString('en-GB', { maximumFractionDigits: 0 });

export default function ExecutiveOverview({ summary, stale, onIssue, onCases, onSimulations }: {
  summary: OperationalSummary; stale: boolean; onIssue: (issue: SummaryIssue) => void;
  onCases: () => void; onSimulations: () => void;
}) {
  const [filter, setFilter] = useState<Filter>('priority');
  const orderedRows = [...summary.preventionRows].sort((a, b) => {
    const rank = (state: PreventionRow['state']) => state === 'shortage' ? 0 : state === 'forecast' ? 1 : state === 'unknown' ? 2 : 3;
    const stateOrder = rank(a.state) - rank(b.state);
    if (stateOrder) return stateOrder;
    if (a.state === 'forecast' && b.state === 'forecast' && a.week !== b.week) return (a.week ?? Infinity) - (b.week ?? Infinity);
    const dateOrder = (a.decisionBy ? Date.parse(a.decisionBy) : Infinity) - (b.decisionBy ? Date.parse(b.decisionBy) : Infinity);
    return dateOrder || a.name.localeCompare(b.name, 'en');
  });
  const priorityCount = summary.preventionRows.filter(row => row.state === 'shortage' || row.state === 'unknown'
    || row.state === 'forecast' && row.week !== null && row.week <= 8).length;
  const windows = warningWindows(summary.preventionRows);
  const rows = orderedRows.filter(row => filter === 'all' || (filter === 'priority'
    ? row.state === 'shortage' || row.state === 'unknown' || row.state === 'forecast' && row.week !== null && row.week <= 8
    : filter === 'future'
    ? row.state === 'forecast' && row.week !== null && row.week <= 8
    : filter === 'unknown' ? !row.forecastComplete : row.state === filter));
  const caseIssues = summary.issues.filter(issue => issue.caseId);
  function review(row: PreventionRow) {
    onIssue({ id: `planning-${row.medicineId}`, medicineId: row.medicineId,
      severity: row.state === 'shortage' ? 'critical' : 'warning', title: row.name, detail: row.driver });
  }
  return <section className="executive-overview" aria-labelledby="operational-summary-title">
    <div className="executive-title"><div><span className="eyebrow">At the snapshot</span>
      <h2 id="operational-summary-title">Supply outlook</h2></div></div>
    <div className="executive-cards">
      <button type="button" className="executive-card card-critical" aria-pressed={filter === 'shortage'} onClick={() => setFilter('shortage')}>
        <span className="executive-label">Recorded shortages</span><strong>{stale ? '—' : summary.existingShortages}</strong><small>No stock at the snapshot</small>
      </button>
      <button type="button" className="executive-card card-warning" aria-pressed={filter === 'future'} onClick={() => setFilter('future')}>
        <span className="executive-label">Forecast risks</span><strong>{stale ? '—' : summary.prospectiveWarnings}</strong><small>Shortfall within 8 weeks</small>
      </button>
      <button type="button" className="executive-card card-review" onClick={onCases}>
        <span className="executive-label">Awaiting review</span><strong>{stale ? '—' : summary.humanReviewCases.length}</strong><small>Cases requiring review · {summary.attentionCases.length} unresolved cases</small>
      </button>
    </div>
    <p className="executive-key">Forecast risks depend on assumed deliveries; they are not clinical severity or probabilities.</p>
    <section className="panel prevention-worklist" aria-labelledby="priority-list-title">
      <div className="panel-header"><div><h3 id="priority-list-title">Prioritised worklist</h3>
        <p>Recorded shortages first, then the nearest projected shortfalls. Review the evidence before opening a case.</p></div>
        <button className="button secondary" onClick={onSimulations}>Compare a disruption</button>
      </div>
      <div className="prevention-filters" aria-label="Filter warning worklist">
        {([['priority', `Supply risks · ${priorityCount}`], ['future', `Forecast ≤8 weeks · ${summary.prospectiveWarnings}`], ['shortage', `Recorded shortages · ${summary.existingShortages}`], ['unknown', `Missing evidence · ${summary.unknownForecasts}`], ['all', `All medicines · ${summary.medicineCount}`]] as const).map(([id, label]) =>
          <button key={id} type="button" aria-pressed={filter === id} onClick={() => setFilter(id)}>{label}</button>)}
      </div>
      {stale && <p className="priority-stale">Read-only historical projection. Dates are relative to the original snapshot; current availability and safe intervention timing are not confirmed.</p>}
      <div className="warning-timeline" aria-label="Projected shortfalls by week from the snapshot">
        <div className="timeline-intro"><strong>8-week outlook</strong><span>First shortfall for medicines with stock, relative to the snapshot</span></div>
        <div className="timeline-windows">
          <div><span>Weeks 1–3</span><strong>{stale ? '—' : windows.near}</strong><small>medicines</small></div>
          <div><span>Weeks 4–5</span><strong>{stale ? '—' : windows.middle}</strong><small>medicines</small></div>
          <div><span>Weeks 6–8</span><strong>{stale ? '—' : windows.early}</strong><small>medicines</small></div>
        </div>
      </div>
      {rows.length === 0 ? <p className="empty">{!summary.hasCompleteForecasts || stale
        ? 'There is no complete current assessment for this selection. Review the source status.'
        : 'No medicines match this view in the published snapshot. This is not a guarantee of future supply.'}</p>
        : <div className="prevention-table-wrap"><table className="prevention-table" role="table">
          <caption className="sr-only">Recorded stock and receipt-aware prospective shortages. Units are medicine-specific, not doses.</caption>
          <thead><tr><th>Medicine</th><th>Recorded stock</th><th>Projected shortfall</th><th>Supply evidence</th><th>Review by</th><th><span className="sr-only">Review medicine</span></th></tr></thead>
          <tbody>{rows.map(row => <tr key={row.medicineId} className={`prevention-${row.state}`} role="row">
            <th scope="row"><strong>{row.name}</strong><small>{row.formulation}</small></th>
            <td data-label="Recorded stock" role="cell"><strong>{quantity(row.stock)} units</strong><small>{row.daysCover} days excluding deliveries</small></td>
            <td data-label="Projected shortfall" role="cell"><span className={`prevention-state state-${row.state}`}>{row.state === 'shortage' ? 'Already at zero'
              : row.state === 'unknown' ? 'Unknown' : row.week === null ? 'None in 26 weeks' : `Week ${row.week}`}</span>
              {row.shortfallAt && row.state !== 'shortage' && <small>{date(row.shortfallAt)} — week-ending estimate</small>}</td>
            <td data-label="Supply evidence" role="cell"><details><summary>Why this outlook?</summary><p>{row.driver}</p>
              <p>{row.confirmedReceipts === null ? 'Receipt commitments are not separately identified.'
                : `${quantity(row.confirmedReceipts)} confirmed and ${quantity(row.assumedReceipts ?? 0)} assumed units in the first 8 weeks.`}</p></details></td>
            <td data-label="Review by" role="cell">{row.decisionBy ? <><strong>{row.decisionUrgent ? 'Immediate review' : date(row.decisionBy)}</strong>
              <small>{row.decisionUrgent ? 'Already inside the sourcing/review allowance at the snapshot' : 'Illustrative sourcing/review allowance'}</small></> : 'Not assessed'}</td>
            <td role="cell"><button className="button secondary" onClick={() => review(row)} aria-label={`Review risk for ${row.name}`}>Review risk</button></td>
          </tr>)}</tbody>
        </table></div>}
      <p className="prevention-footnote">Forecasts include explicitly assumed replenishment, not guaranteed supplier deliveries.
        Review-by dates are planning prompts, not clinical instructions. National totals can hide local constraints.</p>
    </section>
    {caseIssues.length > 0 && <details className="panel prevention-case-followup"><summary>Existing case follow-up ({caseIssues.length} signals)</summary>
      <div className="priority-list">{caseIssues.map(issue => <button key={issue.id} className={`priority-row priority-${issue.severity}`} onClick={() => onIssue(issue)}>
        <span><strong>{issue.title}</strong><small>{issue.detail}</small></span><span>Review case</span></button>)}</div>
    </details>}
  </section>;
}
