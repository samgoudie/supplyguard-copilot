import { useCallback, useEffect, useRef, useState } from 'react';
import { createCase, decide, execute, getWorkspace, investigate, invalidate } from './api';
import type { SupplyCase, Workspace } from './contracts';

type Tab = 'operations' | 'evidence' | 'architecture' | 'readiness';
const specialistNames = ['Prediction', 'Criticality', 'Sourcing', 'Allocation', 'Communication'];
const fmt = (date: string) => new Date(date).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' });
const readable = (value: string) => value.replace(/([a-z])([A-Z])/g, '$1 $2').replace(/[-_]/g, ' ');
const running = (item: SupplyCase) => /investigat|running|queued/i.test(item.status);
const statusTone = (status: string) => /fail|reject|error|invalid|block/i.test(status) ? 'danger'
  : /complet|approv|resolv|passed|ready|simulat/i.test(status) ? 'success'
    : /pending|review|escalat|warning|stale/i.test(status) ? 'warning' : 'neutral';

export default function App() {
  const [workspace, setWorkspace] = useState<Workspace | null>(null);
  const [selected, setSelected] = useState<string | null>(null);
  const [tab, setTab] = useState<Tab>('operations');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [scenario, setScenario] = useState('normal-shortage');
  const [note, setNote] = useState('');
  const [lastRefresh, setLastRefresh] = useState<Date | null>(null);
  const mounted = useRef(true);

  const refresh = useCallback(async () => {
    const next = await getWorkspace();
    if (!mounted.current) return;
    setWorkspace(next);
    setLastRefresh(new Date());
    setSelected(current => current ?? next.cases[0]?.id ?? null);
  }, []);
  useEffect(() => {
    mounted.current = true;
    void refresh().catch((reason: unknown) => setError(message(reason)));
    const timer = setInterval(() => { void refresh().catch((reason: unknown) => setError(message(reason))); }, 5000);
    return () => { mounted.current = false; clearInterval(timer); };
  }, [refresh]);

  async function act(operation: () => Promise<unknown>) {
    setBusy(true);
    setError(null);
    try {
      await operation();
      await refresh();
    } catch (reason: unknown) {
      setError(message(reason));
    } finally {
      setBusy(false);
    }
  }

  const current = workspace?.cases.find(item => item.id === selected);
  const cases = workspace?.cases ?? [];
  const active = cases.filter(item => running(item)).length;
  const pending = cases.filter(item => item.proposal && !item.receipt && !/approved|rejected/i.test(item.approval?.status ?? '')).length;
  const completed = cases.filter(item => item.receipt).length;

  return <div className="app">
    <aside className="sidebar">
      <a className="brand" href="/" aria-label="SupplyGuard Copilot home"><span className="brand-mark">S</span><span>SupplyGuard<small>COPILOT</small></span></a>
      <div className="workspace-label">MEDICINE SUPPLY OPERATIONS</div>
      <nav aria-label="Main navigation">
        {([['operations', '◈', 'Operations'], ['evidence', '▤', 'Evidence register'], ['architecture', '▦', 'Azure architecture'], ['readiness', '◎', 'Readiness & limits']] as const)
          .map(([id, icon, label]) => <button key={id} className={tab === id ? 'nav active' : 'nav'} onClick={() => setTab(id)} aria-current={tab === id ? 'page' : undefined}><span>{icon}</span>{label}</button>)}
      </nav>
      <div className="sidebar-bottom">
        <span className="status-dot" />Synthetic environment
        <p>No patient data.<br />No live partner actions.</p>
        <div className="avatar">{workspace?.user.name?.slice(0, 1) ?? 'S'}</div>
        <strong>{workspace?.user.name ?? 'Authenticating'}</strong>
        <small>{workspace?.user.email ?? 'Entra-protected workspace'}</small>
      </div>
    </aside>
    <main>
      <header className="topbar"><span>Norwegian medicines / <strong>Capstone workspace</strong></span>{!workspace && <a className="button primary" href="/auth/login">Sign in with Microsoft</a>}<span className="pill neutral">{workspace?.runtime.profile ?? 'Connecting'}</span></header>
      <div className="page">
        <div className="safety-banner"><span>!</span><div><strong>Synthetic demonstrator</strong> — recommendations are nonbinding. Clinical rules and all external action receipts are simulated; no stock is moved or message sent.</div></div>
        <div className="page-heading"><div><div className="eyebrow">EVIDENCE FIRST. HUMAN CONTROL.</div><h1>{tab === 'operations' ? 'Supply operations' : tab === 'evidence' ? 'Evidence register' : tab === 'architecture' ? 'Azure architecture' : 'Readiness & limitations'}</h1><p>{tab === 'operations' ? 'Investigate supply risk. Review the evidence. Authorise a simulation.' : 'Traceable design, clear boundaries and no hidden production claims.'}</p></div><button className="button secondary" onClick={() => void act(refresh)} disabled={busy}>↻ Refresh</button></div>
        {error && <div className="error" role="alert"><strong>Operation not confirmed.</strong> {error}<button onClick={() => setError(null)} aria-label="Dismiss error">×</button></div>}
        {!workspace && !error && <div className="loading"><div className="spinner" />Connecting to the authenticated workspace…</div>}
        {workspace && <>
          <div className="runtime-strip"><span><span className="status-dot" />{workspace.runtime.workflow}</span><span>Model <strong>{workspace.runtime.model || 'Not configured'}</strong></span><span>{workspace.runtime.geography}</span><span title={workspace.runtime.modelVersion}>Version {workspace.runtime.modelVersion || 'Not configured'}</span></div>
          {tab === 'operations' && <>
            <div className="stats"><Stat label="Tracked cases" value={cases.length} note="Versioned synthetic scenarios" /><Stat label="Investigations running" value={active} note="Bounded specialist workflow" /><Stat label="Awaiting review" value={pending} note="Evidence-bound proposals" /><Stat label="Simulated receipts" value={completed} note="Zero real-world actions" /></div>
            <div className="operations-grid">
              <section className="panel case-panel"><div className="panel-header"><h2>Shortage cases</h2><span className="count">{cases.length}</span></div>
                <div className="new-case"><label htmlFor="scenario">Create a synthetic case</label><select id="scenario" value={scenario} onChange={event => setScenario(event.target.value)} disabled={busy}>{workspace.scenarios.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}</select><p>{workspace.scenarios.find(item => item.id === scenario)?.description}</p><button className="button primary" disabled={busy} onClick={() => void act(async () => { const item = await createCase(scenario); setSelected(item.id); })}>+ Create case</button></div>
                <div className="case-list">{cases.length === 0 && <div className="empty">No cases yet. Create a scenario to begin.</div>}{cases.map(item => <button key={item.id} className={selected === item.id ? 'case-card selected' : 'case-card'} onClick={() => { setSelected(item.id); setNote(''); }}><div className="row"><span className="case-code">{item.product.code}</span><Badge status={item.status} /></div><strong>{item.product.name}</strong><span>{item.product.strength} · {item.product.formulation}</span><div className="row case-meta"><span>{item.stock.daysCover.toFixed(1)} days cover</span><span>v{item.version}</span></div></button>)}</div>
              </section>
              <div className="case-workspace">{current ? <CaseWorkspace item={current} busy={busy} note={note} setNote={setNote} act={act} /> : <section className="panel welcome"><div className="welcome-icon">◈</div><h2>From supply signal to reviewed action</h2><p>Create a case to investigate a reproducible synthetic shortage. Five specialists expose their evidence, proposals and limits before you make a decision.</p><div className="journey">Forecast → Assess → Source → Allocate → Draft</div><p className="muted">A case starts empty. Outputs appear only after an investigation runs.</p></section>}</div>
            </div>
          </>}
          {tab === 'evidence' && <section className="panel"><div className="panel-header"><h2>Versioned case evidence</h2><span className="pill neutral">Source-linked</span></div><p className="section-copy">Hashes identify captured records; they are not independent proof of clinical validity. Download a bundle for the full case, observed tool trace and runtime metadata.</p>{cases.length === 0 && <div className="empty">Evidence appears when a synthetic case is created.</div>}{cases.map(item => <div className="evidence-group" key={item.id}><div className="row"><h3>{item.title}</h3><a className="button secondary" href={`/api/cases/${encodeURIComponent(item.id)}/evidence`} download>↓ Evidence bundle</a></div><EvidenceList item={item} /></div>)}</section>}
          {tab === 'architecture' && <section className="panel architecture"><div className="panel-header"><h2>Six logical components. Explicit safety boundaries.</h2><a className="button secondary" href="/api/architecture.svg" target="_blank" rel="noreferrer">Open drawing ↗</a></div><img src="/api/architecture.svg" alt="SupplyGuard architecture: staff browser to App Service; Durable Functions coordinates Foundry inference, SQL, ADLS and evidence Blob Storage. Entra and Monitor are cross-cutting." /><div className="callout"><strong>Design versus deployment</strong><p>The drawing must be read with its verification label. Private networking, resilience and deployed resources are not inferred from icons. Fabric, API Management, Service Bus and AI Search are optional extensions, not hidden dependencies.</p></div></section>}
          {tab === 'readiness' && <section className="panel"><div className="panel-header"><h2>What this demonstration does—and does not—prove</h2></div><div className="readiness-grid">{workspace.readiness.map(item => <article key={item.name}><Badge status={item.status} /><h3>{item.name}</h3><p>{item.detail}</p></article>)}</div><div className="callout"><strong>Explicit non-goals</strong><p>No patient-specific treatment, dose conversion, statutory reporting, real purchasing or clinical validation. Simulated pharmacist feedback is fictional scenario input, not an interview or endorsement. Synthetic measurements do not establish patient outcomes.</p></div></section>}
        </>}
        <footer><span>SupplyGuard Copilot · Bounded autonomy, accountable decisions</span><span>{lastRefresh ? `Updated ${lastRefresh.toLocaleTimeString('en-GB')}` : 'Not synchronised'}</span></footer>
      </div>
    </main>
  </div>;
}

function CaseWorkspace({ item, busy, note, setNote, act }: { item: SupplyCase; busy: boolean; note: string; setNote: (value: string) => void; act: (operation: () => Promise<unknown>) => Promise<void> }) {
  const [detailTab, setDetailTab] = useState<'findings' | 'activity' | 'drafts'>('findings');
  const isRunning = running(item);
  const approved = item.approval?.status.toLowerCase() === 'approved';
  const canInvestigate = /^(open|failed)$/i.test(item.status);
  const canReview = !!item.proposal && item.status === 'awaitingApproval' && item.approval?.status === 'pending' && !item.receipt;
  return <>
    <section className="panel detail-header">
      <div className="row"><span className="eyebrow">CASE {item.id.slice(0, 8).toUpperCase()}</span><Badge status={item.status} /></div>
      <h2>{item.title}</h2><p>{item.product.name} · {item.product.strength} · {item.product.formulation} · {item.product.route}</p>
      <div className="stock-strip"><div><small>On hand</small><strong>{item.stock.onHand.toLocaleString('en-GB')} <em>units</em></strong></div><div><small>Daily demand</small><strong>{item.stock.dailyDemand} <em>units</em></strong></div><div><small>Stock cover</small><strong>{item.stock.daysCover.toFixed(1)} <em>days</em></strong></div></div>
      <div className="row"><span className="muted">Observed {fmt(item.stock.observedAt)} · version {item.version}</span><button className="button primary" disabled={busy || !canInvestigate || !!item.receipt} onClick={() => void act(() => investigate(item))}>{isRunning ? 'Investigation running…' : 'Run investigation'}</button></div>
      {item.error && <div className="error" role="alert">{item.error}</div>}
    </section>
    <section className="panel specialists"><div className="panel-header"><h2>Specialist workflow</h2><span className="muted">Observable activity—not chain-of-thought</span></div><div className="specialist-grid">{specialistNames.map((name, index) => { const specialist = item.specialists.find(s => s.name.toLowerCase() === name.toLowerCase()); return <div className="specialist" key={name}><span className="step">{index + 1}</span><strong>{name}</strong><Badge status={specialist?.status ?? 'notRun'} /><p>{specialist?.summary ?? 'Not run. No output generated.'}</p></div>; })}</div></section>
    <section className="panel">
      <div className="detail-tabs">{(['findings', 'activity', 'drafts'] as const).map(id => <button key={id} className={detailTab === id ? 'active' : ''} onClick={() => setDetailTab(id)}>{id === 'findings' ? 'Evidence & findings' : id === 'activity' ? `Agent activity (${item.activity.length})` : 'Bilingual drafts'}</button>)}</div>
      {detailTab === 'findings' && <div className="findings">
        <div className="findings-metrics"><div><span>Forecast risk</span><strong>{item.forecast?.risk ?? 'Not assessed'}</strong><small>{item.forecast ? `${item.forecast.daysUntilStockout.toFixed(1)} days · ${item.forecast.method}` : 'Numerical forecast tool'}</small></div><div><span>Criticality</span><strong>{item.criticality?.level ?? 'Not assessed'}</strong><small>{item.criticality ? `Score ${item.criticality.score} · synthetic rubric` : 'Not a clinical determination'}</small></div></div>
        {item.criticality && <ul className="factors">{item.criticality.factors.map(factor => <li key={factor}>{factor}</li>)}</ul>}
        <h3>Candidate alternatives</h3>{item.candidates.length === 0 ? <p className="muted">No candidates retrieved yet.</p> : <div className="table-scroll"><table><thead><tr><th>Supplier / product</th><th>Compatibility</th><th>Supply</th><th>Decision</th></tr></thead><tbody>{item.candidates.map(candidate => <tr key={candidate.id}><td><strong>{candidate.supplier}</strong><small>{candidate.productCode}</small></td><td>{candidate.strength}<small>{candidate.formulation} · {candidate.route}</small></td><td>{candidate.availableUnits} units<small>{candidate.leadDays} day lead · {fmt(candidate.observedAt)}</small></td><td><Badge status={candidate.eligible ? 'Eligible' : 'Rejected'} /><small>{candidate.reason}</small></td></tr>)}</tbody></table></div>}
        <h3>Constrained allocation proposal</h3>{item.allocation.length === 0 ? <p className="muted">No allocation generated. The model cannot override stock constraints.</p> : <div className="allocations">{item.allocation.map(row => <div key={row.region}><div className="row"><strong>{row.region}</strong><span>{row.allocated} / {row.demand} units</span></div><div className="bar"><span style={{ width: `${row.demand > 0 ? Math.min(100, row.allocated / row.demand * 100) : 0}%` }} /></div></div>)}</div>}
        <h3>Captured evidence</h3><EvidenceList item={item} />
      </div>}
      {detailTab === 'activity' && <div className="activity"><div className="trace-metrics"><span>{item.metrics.modelCalls} model calls</span><span>{item.metrics.toolCalls} tool calls</span><span>{item.metrics.inputTokens + item.metrics.outputTokens} tokens</span><span>{(item.metrics.durationMs / 1000).toFixed(1)}s</span></div>{item.activity.length === 0 ? <p className="empty">No activity recorded. Start an investigation.</p> : item.activity.map((event, index) => <div className="event" key={`${event.at}-${index}`}><span className="event-dot" /><div><div className="row"><strong>{event.specialist}</strong><time>{fmt(event.at)}</time></div><span className="event-kind">{event.kind}</span><p>{event.message}</p></div></div>)}</div>}
      {detailTab === 'drafts' && (item.communication ? <div className="draft-grid"><article><div className="row"><h3>English</h3><Badge status="Draft" /></div><p>{item.communication.english}</p></article><article><div className="row"><h3>Norsk</h3><Badge status="Draft" /></div><p lang="nb">{item.communication.norwegian}</p></article><div className="callout">Not sent. Requires clinical and communications review. Professional translation has not been validated.</div></div> : <p className="empty">No communication generated. Nothing has been sent.</p>)}
    </section>
    <section className="panel approval-panel"><div className="panel-header"><h2>Human decision boundary</h2><Badge status={item.approval?.status ?? 'No proposal'} /></div>
      {item.proposal ? <><p>{item.proposal.summary}</p><div className="proposal-meta"><span>Proposal v{item.proposal.version}</span><span>Expires {fmt(item.proposal.expiresAt)}</span><code title={item.proposal.hash}>{item.proposal.hash.slice(0, 20)}…</code></div>
        <label htmlFor="review-note">Reviewer rationale</label><textarea id="review-note" value={note} onChange={event => setNote(event.target.value)} placeholder="Record why this synthetic proposal is acceptable or should be rejected." maxLength={500} disabled={busy || !canReview} />
        <div className="action-row"><button className="button primary" disabled={busy || !canReview || !note.trim()} onClick={() => void act(() => decide(item, 'approve', note))}>Approve simulation</button><button className="button secondary danger-text" disabled={busy || !canReview || !note.trim()} onClick={() => void act(() => decide(item, 'reject', note))}>Reject</button><button className="button secondary" disabled={busy || !approved || !!item.receipt || isRunning} onClick={() => void act(() => execute(item))}>Execute simulated action</button></div>
        {item.approval?.by && item.approval.at && <p className="muted">Decision by {item.approval.by} · {fmt(item.approval.at)} · {item.approval.note}</p>}
      </> : <p className="muted">Run an investigation first. A reviewer cannot approve a missing proposal.</p>}
      {item.receipt && <div className="receipt"><strong>✓ Simulated execution receipt</strong><code>{item.receipt.id}</code><span>{fmt(item.receipt.at)} · No real stock movement or external communication.</span></div>}
      <details><summary>Demonstrate changed-evidence protection</summary><p>A controlled synthetic source update supersedes the evidence and invalidates the proposal/approval. It does not update any real partner system.</p><button className="button secondary" disabled={busy || isRunning || !!item.receipt} onClick={() => void act(() => invalidate(item))}>Simulate source change</button></details>
    </section>
  </>;
}

function Badge({ status }: { status: string }) { return <span className={`pill ${statusTone(status)}`}>{readable(status)}</span>; }
function Stat({ label, value, note }: { label: string; value: number; note: string }) { return <article className="stat"><span>{label}</span><strong>{value}</strong><small>{note}</small></article>; }
function EvidenceList({ item }: { item: SupplyCase }) { return <div className="evidence-list">{item.evidence.length === 0 ? <p className="muted">No captured evidence.</p> : item.evidence.map(row => <div key={row.id}><span className="document-icon">▤</span><div><strong>{row.label}</strong><small>{row.source} · {fmt(row.at)}</small><code title={row.hash}>SHA-256 {row.hash.slice(0, 28)}…</code></div></div>)}</div>; }
function message(reason: unknown): string { return reason instanceof Error ? reason.message : 'Unexpected failure. Refresh before retrying; no action is confirmed.'; }
