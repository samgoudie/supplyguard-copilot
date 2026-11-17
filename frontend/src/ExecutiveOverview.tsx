import { useState } from 'react';
import type { OperationalSummary, PreventionRow, SummaryIssue } from './operational-summary';
import './prevention.css';

type Filter = 'future' | 'shortage' | 'unknown' | 'all';
const date = (value: string) => new Date(value).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric' });
const quantity = (value: number) => value.toLocaleString('en-GB', { maximumFractionDigits: 0 });

export default function ExecutiveOverview({ summary, stale, onIssue, onCases, onSimulations }: {
  summary: OperationalSummary; stale: boolean; onIssue: (issue: SummaryIssue) => void;
  onCases: () => void; onSimulations: () => void;
}) {
  const [filter, setFilter] = useState<Filter>('future');
  const rows = summary.preventionRows.filter(row => filter === 'all' || (filter === 'future'
    ? row.state === 'forecast' && row.week !== null && row.week <= 8
    : filter === 'unknown' ? !row.forecastComplete : row.state === filter));
  const caseIssues = summary.issues.filter(issue => issue.caseId);
  function review(row: PreventionRow) {
    onIssue({ id: `planning-${row.medicineId}`, medicineId: row.medicineId,
      severity: row.state === 'shortage' ? 'critical' : 'warning', title: row.name, detail: row.driver });
  }
  return <section className="executive-overview" aria-labelledby="operational-summary-title">
    <div className="executive-title"><div><span className="eyebrow">From warning to intervention</span>
      <h2 id="operational-summary-title">Prevent the next shortage</h2></div>
      <span className={`executive-status ${stale ? 'status-unknown' : summary.existingShortages ? 'status-critical' : 'status-warning'}`}>
        {stale ? 'Historical signals — not current' : 'Stock and risk are separate measures'}
      </span>
    </div>
    <div className="executive-cards">
      <button type="button" className="executive-card card-critical" aria-pressed={filter === 'shortage'} onClick={() => setFilter('shortage')}>
        <span className="executive-label">Shortages at snapshot</span><strong>{stale ? '—' : summary.existingShortages}</strong><small>Medicines with no recorded stock</small>
      </button>
      <button type="button" className="executive-card card-warning" aria-pressed={filter === 'future'} onClick={() => setFilter('future')}>
        <span className="executive-label">Future shortfalls ≤8 weeks</span><strong>{stale ? '—' : summary.prospectiveWarnings}</strong><small>{summary.earlyWarnings} warnings in weeks 6–8 with stock at the snapshot</small>
      </button>
      <button type="button" className="executive-card card-review" onClick={onCases}>
        <span className="executive-label">Human review</span><strong>{stale ? '—' : summary.pendingCases.length}</strong><small>Valid proposals awaiting a decision; {summary.attentionCases.length} unresolved cases</small>
      </button>
      <button type="button" className="executive-card card-coverage" aria-pressed={filter === 'unknown'} onClick={() => setFilter('unknown')}>
        <span className="executive-label">Incomplete forecasts</span><strong>{stale ? '—' : summary.unknownForecasts}</strong><small>{summary.medicineCount} medicines in the recorded portfolio</small>
      </button>
    </div>
    <p className="executive-key"><strong>Red:</strong> recorded shortages. <strong>Amber:</strong> a future shortfall despite stock at the snapshot.
      These are conditional supply projections, not clinical severity or calibrated probabilities.</p>
    <section className="panel prevention-worklist" aria-labelledby="priority-list-title">
      <div className="panel-header"><div><h3 id="priority-list-title">Early-warning worklist</h3>
        <p>Review the supply gap while there is still time to respond.</p></div>
        <button className="button secondary" onClick={onSimulations}>Compare a disruption</button>
      </div>
      <div className="prevention-filters" aria-label="Filter warning worklist">
        {([['future', 'Next 8 weeks'], ['shortage', 'Recorded shortages'], ['unknown', 'Missing evidence'], ['all', `All ${summary.medicineCount} medicines`]] as const).map(([id, label]) =>
          <button key={id} type="button" aria-pressed={filter === id} onClick={() => setFilter(id)}>{label}</button>)}
      </div>
      {stale && <p className="priority-stale">Read-only historical projection. Dates are relative to the original snapshot; current availability and safe intervention timing are not confirmed.</p>}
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
            <td role="cell"><button className="button secondary" onClick={() => review(row)} aria-label={`Review forecast for ${row.name}`}>Review forecast</button></td>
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
