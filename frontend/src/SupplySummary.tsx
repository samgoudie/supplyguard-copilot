import type { OperationalSummary, SummaryAlert, SummaryIssue } from './operational-summary';
import { shouldHandleNavigation, workspacePageHref } from './workspace-navigation';

interface Props {
  summary: OperationalSummary | null;
  refreshError: string | null;
  operationError: string | null;
  onNavigate: (medicineId: string, caseId?: string) => void;
}

export default function SupplySummary({ summary, refreshError, operationError, onNavigate }: Props) {
  const unavailable = !summary || !summary.hasCompleteForecasts || !!refreshError;
  const tone = summary?.criticalCount ? 'critical' : unavailable ? 'unknown'
    : summary.warningCount || summary.attentionCases.length || operationError ? 'warning' : 'clear';
  const label = summary?.criticalCount ? refreshError ? 'Last known critical issues' : 'Critical issues need attention'
    : unavailable ? 'Incomplete picture'
    : tone === 'warning' ? 'Attention required' : 'No flagged issues in this snapshot';
  const attentionClass = summary?.attentionCases.length ? 'summary-warning' : summary && !refreshError ? 'summary-clear' : undefined;
  const first = summary?.earliestShortage;
  const lead = !summary ? refreshError ? 'The workspace could not be loaded. Supply status is not confirmed.' : 'Loading the supply position and case alerts.'
    : summary.medicineCount === 0 ? 'No medicine snapshots are available. The supply position cannot be assessed.'
      : `${summary.shortageRisks.length} of ${summary.medicineCount} medicines have a projected shortfall within 8 weeks.`
        + (first ? ` Earliest: ${first.name}, week ${first.week} (${new Date(first.weekEnding).toLocaleDateString('en-GB', { day: 'numeric', month: 'short' })}).` : '');
  return <section className={`supply-summary supply-summary--${tone}`} id="overview" aria-labelledby="supply-summary-title">
    <div className="summary-heading">
      <div><span className="eyebrow">EXECUTIVE OVERVIEW</span><h1 id="supply-summary-title" tabIndex={-1}>Supply at a glance</h1></div>
      <span className={`summary-status summary-status--${tone}`}>{label}</span>
    </div>
    <p className="summary-lead">{lead}</p>
    <dl className="summary-metrics">
      <div className="summary-critical"><dt>Critical issues</dt><dd>{summary ? summary.criticalCount : '\u2014'}</dd></div>
      <div className="summary-warning"><dt>Warnings</dt><dd>{summary ? summary.warningCount : '\u2014'}</dd></div>
      <div className={attentionClass}><dt>Cases needing attention</dt><dd>{summary ? summary.attentionCases.length : '\u2014'}</dd></div>
    </dl>
    {refreshError && <p className="summary-problem" role="alert"><strong>Workspace refresh failed.</strong> {refreshError} Any figures shown are from the last successful load.</p>}
    {operationError && <p className="summary-problem"><strong>An operation was not confirmed.</strong> Review the error details below before continuing.</p>}
    {summary && <>
      <AlertList alerts={summary.alerts.slice(0, 3)} onNavigate={onNavigate} />
      {summary.alerts.length > 3 && <details className="summary-more"><summary>View {summary.alerts.length - 3} more affected medicines</summary>
        <AlertList alerts={summary.alerts.slice(3)} onNavigate={onNavigate} />
      </details>}
      {summary.attentionCases.length > 0 && <p className="summary-review">
        {summary.attentionCases.length} unresolved {summary.attentionCases.length === 1 ? 'case needs' : 'cases need'} attention.{' '}
        {summary.pendingCases.length > 0 && <>{summary.pendingCases.length} {summary.pendingCases.length === 1 ? 'recommendation is' : 'recommendations are'} ready for approval.{' '}</>}
        <a href={workspacePageHref('cases', summary.attentionCases[0].product.code, summary.attentionCases[0].id)} onClick={event => {
          if (!shouldHandleNavigation(event)) return;
          event.preventDefault();
          onNavigate(summary.attentionCases[0].product.code, summary.attentionCases[0].id);
        }}>View next case</a>
      </p>}
    </>}
  </section>;
}

function AlertList({ alerts, onNavigate }: { alerts: SummaryAlert[]; onNavigate: Props['onNavigate'] }) {
  if (!alerts.length) return null;
  return <ul className="summary-issues">{alerts.map(alert => <li key={alert.medicineId}>
    <span className={`summary-issue-marker summary-issue-marker--${alert.severity}`} aria-hidden="true">!</span>
    <div><strong><span className="summary-severity">{alert.severity}</span> {alert.primary.title}</strong>
      <details className="summary-alert-details">
        <summary>{alert.issues.length > 1 ? `View ${alert.issues.length} related details` : 'View details'}</summary>
        <ul className="summary-signals">{alert.issues.map(issue => <li key={issue.id}>
          <strong><span className="summary-severity">{issue.severity}</span> {issue.title}</strong><p>{issue.detail}</p><IssueLink issue={issue} onNavigate={onNavigate} showCaseId />
        </li>)}</ul>
      </details>
    </div>
    <IssueLink issue={alert.primary} onNavigate={onNavigate} />
  </li>)}</ul>;
}

function IssueLink({ issue, onNavigate, showCaseId = false }: { issue: SummaryIssue; onNavigate: Props['onNavigate']; showCaseId?: boolean }) {
  return <a href={workspacePageHref(issue.caseId ? 'cases' : 'outlook', issue.medicineId, issue.caseId)} onClick={event => {
    if (!shouldHandleNavigation(event)) return;
    event.preventDefault();
    onNavigate(issue.medicineId, issue.caseId);
  }}
    aria-label={`${issue.title}: view ${issue.caseId ? `case ${issue.caseId}` : 'medicine'}`}>
    View {issue.caseId ? `case${showCaseId ? ` ${issue.caseId.slice(0, 8)}` : ''}` : 'medicine'}
  </a>;
}
