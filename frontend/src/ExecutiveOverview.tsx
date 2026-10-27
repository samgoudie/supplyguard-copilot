import { useState } from 'react';
import type { OperationalSummary, SummaryIssue } from './operational-summary';

type Filter = 'all' | 'critical' | 'warning';

export default function ExecutiveOverview({ summary, stale, onIssue, onCases, onSimulations }: {
  summary: OperationalSummary; stale: boolean; onIssue: (issue: SummaryIssue) => void;
  onCases: () => void; onSimulations: () => void;
}) {
  const [filter, setFilter] = useState<Filter>('all');
  const [expanded, setExpanded] = useState(false);
  const alerts = summary.alerts.filter(alert => filter === 'all' || alert.severity === filter);
  const complete = summary.hasCompleteForecasts && !stale;
  return <section className="executive-overview" aria-labelledby="operational-summary-title">
    <div className="executive-title"><div><span className="eyebrow">Operational priorities</span><h2 id="operational-summary-title">What needs attention now</h2></div>
      <span className={`executive-status ${stale || !summary.medicineCount ? 'status-unknown' : summary.criticalCount ? 'status-critical' : summary.warningCount || !complete ? 'status-warning' : 'status-clear'}`}>
        {stale ? 'Last-known information' : !summary.medicineCount ? 'No data to assess' : summary.criticalCount ? 'Urgent review needed' : summary.warningCount || !complete ? 'Alerts to review' : 'No issues detected'}
      </span>
    </div>
    <div className="executive-cards">
      <button type="button" className="executive-card card-critical" aria-pressed={filter === 'critical'} onClick={() => { setFilter(filter === 'critical' ? 'all' : 'critical'); setExpanded(false); }}>
        <span className="executive-symbol" aria-hidden="true">!</span><span className="executive-label">Urgent</span><strong>{stale ? '—' : summary.criticalCount}</strong><small>Medicines with no stock or a critical case</small>
      </button>
      <button type="button" className="executive-card card-warning" aria-pressed={filter === 'warning'} onClick={() => { setFilter(filter === 'warning' ? 'all' : 'warning'); setExpanded(false); }}>
        <span className="executive-symbol" aria-hidden="true">!</span><span className="executive-label">Alerts</span><strong>{stale ? '—' : summary.warningCount}</strong><small>Other medicines with forecast or case warnings</small>
      </button>
      <button type="button" className="executive-card card-review" onClick={onCases}>
        <span className="executive-symbol" aria-hidden="true">↗</span><span className="executive-label">Human review</span><strong>{stale ? '—' : summary.attentionCases.length}</strong><small>{summary.pendingCases.length} valid proposals awaiting a decision</small>
      </button>
      <div className="executive-card card-coverage"><span className="executive-label">Portfolio coverage</span><strong>{summary.medicineCount}</strong><small>{complete ? 'Medicines with a complete 26-week outlook' : 'Coverage incomplete or stale; no all-clear is inferred'}</small></div>
    </div>
    <p className="executive-key"><strong>Red:</strong> urgent stock/critical issues. <strong>Amber:</strong> forecast or case alerts. Each medicine is counted once at its highest severity. These are operational signals, not clinical severity.</p>
    <div className="executive-detail-grid">
      <section className="panel priority-panel" aria-labelledby="priority-list-title">
        <div className="panel-header"><h3 id="priority-list-title">{filter === 'critical' ? 'Urgent priorities' : filter === 'warning' ? 'Alerts to review' : 'Priority worklist'}</h3>
          {filter !== 'all' && <button className="text-link" onClick={() => setFilter('all')}>Show all priorities</button>}
        </div>
        {stale && <p className="priority-stale">Source refresh failed. These are last-known signals, not confirmation of current availability. Case-changing actions remain blocked.</p>}
        {alerts.length === 0 ? <p className="empty">{!complete ? 'A complete, current picture is not available. Review source status before relying on these counts.' : filter === 'all' ? 'No urgent issues or alerts were detected in this snapshot.' : 'No medicines match this priority.'}</p> :
          <div className="priority-list">{(expanded ? alerts : alerts.slice(0, 6)).map(alert => <button type="button" className={`priority-row priority-${alert.severity}`} key={alert.medicineId} onClick={() => onIssue(alert.primary)}>
            <span className={`priority-tag status-${alert.severity}`}>{alert.severity === 'critical' ? 'Urgent' : 'Alert'}</span><span><strong>{alert.primary.title}</strong><small>{alert.primary.detail}</small>{alert.issues.length > 1 && <small>{alert.issues.length - 1} related {alert.issues.length === 2 ? 'signal' : 'signals'} retained in this medicine’s evidence.</small>}</span><span aria-hidden="true">→</span>
          </button>)}</div>}
        {alerts.length > 6 && <button className="text-link" onClick={() => setExpanded(!expanded)}>{expanded ? 'Show the first 6 priorities' : `Show all ${alerts.length} priority medicines`}</button>}
      </section>
      <section className="panel planning-entry" aria-labelledby="planning-entry-title"><span className="eyebrow">Prepare for disruption</span><h3 id="planning-entry-title">What if demand surges or deliveries stop?</h3><p>Explore a pandemic-like demand shock or a month-long logistics outage in a separate Fabric scenario.</p><p>Compare with the pinned baseline. Your operational dataset and existing cases stay unchanged.</p><button className="button primary" onClick={onSimulations}>Open simulations</button><small>Explicit confirmation is required before paid compute starts.</small></section>
    </div>
  </section>;
}
