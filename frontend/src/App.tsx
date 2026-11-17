import { useCallback, useEffect, useId, useRef, useState } from 'react';
import type { MouseEvent } from 'react';
import { createCase, decide, execute, getWorkspace, investigate, invalidate } from './api';
import type { SupplyCase, Workspace } from './contracts';
import SupplyChat from './SupplyChat';
import DataProvenance from './DataProvenance';
import ExecutiveOverview from './ExecutiveOverview';
import ScenarioPlanningPage from './ScenarioPlanningPage';
import NewsPage from './NewsPage';
import { buildOperationalSummary } from './operational-summary';
import { readWorkspaceLocation, shouldHandleNavigation, workspacePageHref } from './workspace-navigation';
import fjordPhoto from './assets/norway-fjord.jpg';

const fmt = (date: string) => new Date(date).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' });
const readable = (value: string) => value.replace(/([a-z])([A-Z])/g, '$1 $2').replace(/[-_]/g, ' ');
const running = (item: SupplyCase) => /investigat|running|queued/i.test(item.status);
const statusTone = (status: string) => /fail|reject|error|invalid|block|critical|high|stockout/i.test(status) ? 'danger'
  : /pending|review|awaiting|escalat|warning|stale|moderate|medium/i.test(status) ? 'warning'
    : /complet|approved|resolved|passed|ready|simulat|low/i.test(status) ? 'success' : 'neutral';
type MainView = 'dashboard' | 'forecasts' | 'cases' | 'simulations' | 'news';
const pageTitles: Record<MainView, string> = { dashboard: 'Supply dashboard', forecasts: 'Forecast explorer', cases: 'Shortage cases', simulations: 'Simulations', news: 'News' };
const routePages = { dashboard: 'overview', forecasts: 'outlook', cases: 'cases', simulations: 'simulations', news: 'news' } as const;

export default function App() {
  const [route, setRoute] = useState(() => readWorkspaceLocation(new URL(window.location.href)));
  const [workspace, setWorkspace] = useState<Workspace | null>(null);
  const [historical, setHistorical] = useState(false);
  const view = route.page === 'overview' ? 'dashboard' : route.page === 'outlook' ? 'forecasts' : route.page;
  const [selected, setSelected] = useState<string | null>(route.caseId);
  const [selectedMedicine, setSelectedMedicine] = useState<string | null>(route.medicineId);
  const [error, setError] = useState<string | null>(null);
  const [refreshError, setRefreshError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [scenario, setScenario] = useState('normal-shortage');
  const [newMedicine, setNewMedicine] = useState('MED-1042');
  const [note, setNote] = useState('');
  const [lastRefresh, setLastRefresh] = useState<Date | null>(null);
  const [horizon, setHorizon] = useState(13);
  const mounted = useRef(true);
  const refreshEpoch = useRef(0);
  const viewHeading = useRef<HTMLHeadingElement>(null);
  const previousView = useRef<MainView | 'not-found'>('dashboard');
  const readOnly = historical || !!workspace?.readOnly;
  const sourceBlocked = readOnly || !!refreshError;
  const pollEvery = ['Fabric', 'LocalFixture'].includes(workspace?.dataSource?.provider ?? '') && !workspace?.cases.some(running) ? 30000 : 5000;

  useEffect(() => {
    const restoreLocation = () => {
      const next = readWorkspaceLocation(new URL(window.location.href));
      setRoute(next);
      setSelectedMedicine(next.medicineId);
      setSelected(next.caseId);
      if (next.caseId !== selected) setNote('');
    };
    window.addEventListener('popstate', restoreLocation);
    window.addEventListener('hashchange', restoreLocation);
    return () => {
      window.removeEventListener('popstate', restoreLocation);
      window.removeEventListener('hashchange', restoreLocation);
    };
  }, [selected]);
  useEffect(() => {
    document.title = `${view === 'not-found' ? 'Page not found' : pageTitles[view]} | Supply guard`;
  }, [view]);

  const refresh = useCallback(async () => {
    const epoch = ++refreshEpoch.current;
    try {
      const next = await getWorkspace(historical);
      if (!mounted.current || epoch !== refreshEpoch.current) return;
      setWorkspace(next);
      setLastRefresh(new Date());
      setRefreshError(null);
      setScenario(current => next.scenarios.some(item => item.id === current) ? current : next.scenarios[0]?.id ?? '');
      setNewMedicine(current => next.medicines.some(item => item.id === current) ? current : next.medicines[0]?.id ?? '');
      setSelectedMedicine(current => current ?? next.medicines[0]?.id ?? null);
    } catch (reason: unknown) {
      if (mounted.current && epoch === refreshEpoch.current) setRefreshError(message(reason));
      throw reason;
    }
  }, [historical]);
  useEffect(() => {
    mounted.current = true;
    const poll = () => { void refresh().catch(() => undefined); };
    poll();
    const timer = setInterval(poll, pollEvery);
    return () => { mounted.current = false; refreshEpoch.current++; clearInterval(timer); };
  }, [refresh, pollEvery]);

  useEffect(() => {
    if (previousView.current === view) return;
    previousView.current = view;
    window.scrollTo({ top: 0, behavior: 'auto' });
    const frame = requestAnimationFrame(() => viewHeading.current?.focus({ preventScroll: true }));
    return () => cancelAnimationFrame(frame);
  }, [view]);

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
  const medicines = workspace?.medicines ?? [];
  const summary = workspace ? buildOperationalSummary(workspace) : null;
  const missingMedicine = !!workspace && !!selectedMedicine && !medicines.some(item => item.id === selectedMedicine);
  function setView(page: MainView, medicineId: string | null = selectedMedicine, caseId: string | null = selected) {
    const href = workspacePageHref(routePages[page], medicineId, caseId);
    if (href !== window.location.pathname + window.location.search + window.location.hash) window.history.pushState(null, '', href);
    setRoute(readWorkspaceLocation(new URL(window.location.href)));
    setSelectedMedicine(medicineId);
    setSelected(caseId);
    if (caseId !== selected) setNote('');
  }
  function followPage(event: MouseEvent<HTMLAnchorElement>, page: MainView) {
    if (!shouldHandleNavigation(event)) return;
    event.preventDefault();
    setView(page);
  }
  const openCase = (item: SupplyCase) => {
    setNote('');
    setView('cases', item.product.code, item.id);
  };
  const openForecast = (id: string) => {
    setView('forecasts', id, cases.find(item => item.product.code === id)?.id ?? null);
  };

  return <div className="app">
    <a className="skip-link" href="#main-content">Skip to main content</a>
    <aside className="sidebar" aria-label="SupplyGuard workspace">
      <a className="brand" href={workspacePageHref('overview', selectedMedicine, selected)} onClick={event => followPage(event, 'dashboard')} aria-label="Supply guard home, powered by copilot"><GuardMark /><span>Supply guard<small>powered by copilot</small></span></a>
      <span className="sidebar-label">YOUR WORKSPACE</span>
      <nav aria-label="Main navigation">
        {(['dashboard', 'forecasts', 'cases', 'simulations', 'news'] as const).map(page => <a key={page} href={workspacePageHref(routePages[page], selectedMedicine, selected)} className={`nav${view === page ? ' active' : ''}`} aria-current={view === page ? 'page' : undefined} onClick={event => followPage(event, page)}><Icon name={page === 'dashboard' ? 'overview' : page === 'forecasts' ? 'stock' : page === 'simulations' ? 'document' : page === 'news' ? 'news' : 'cases'} />{pageTitles[page]}</a>)}
      </nav>
      <div className="sidebar-motif" aria-hidden="true"><svg viewBox="0 0 100 180"><path d="M50 5C5 30 5 60 50 90s45 60 0 85M50 5c45 25 45 55 0 85s-45 60 0 85M50 5v170" /><path d="M50 35C25 50 25 65 50 80s25 30 0 45-25 30 0 45" /></svg></div>
      <div className="sidebar-caption"><strong>Norwegian roots.</strong><span>Decisions led by people.</span></div>
    </aside>
    <header className="masthead">
      <div className="masthead-identity">
        <div className="workspace-title"><span>Medicine supply</span><strong>{view === 'not-found' ? 'Workspace' : pageTitles[view]}</strong></div>
        <div className="header-medicine-picker"><label htmlFor="header-medicine">Go to a medicine forecast</label><select id="header-medicine" value="" onChange={event => openForecast(event.target.value)} disabled={!medicines.length}><option value="" disabled>Choose a medicine</option>{medicines.map(item => <option key={item.id} value={item.id}>{item.product.name} · {item.product.strength}</option>)}</select></div>
        <div className="workspace-identity"><AccountIdentity workspace={workspace} />{!workspace && <a className="button secondary" href="/auth/login">Sign in with Microsoft</a>}</div>
      </div>
    </header>
    <main id="main-content" tabIndex={-1}>
      <div className="page">
        <div className="safety-banner"><Icon name="info" /><div>{view === 'news' ? <><strong>Public news is separate from generated stock data.</strong> Staff review required. No case, forecast, order or message is changed.</> : <><strong>Demonstration only.</strong> Synthetic stock and forecasts. Staff review required. No orders placed or messages sent.</>}</div></div>
        {workspace?.dataSource && view !== 'news' && <DataProvenance source={workspace.dataSource} lastKnown={sourceBlocked} />}
        {readOnly && <div className="historical-banner" role="status"><strong>Historical snapshot — read-only.</strong> Stock and projections are tied to the displayed observation date, not current availability. Case-changing actions and new scenario runs are blocked.
          <button className="button secondary" onClick={() => historical ? setHistorical(false) : void act(refresh)}>Check current data</button></div>}
        {refreshError && !error && <div className="error" role="alert"><strong>Workspace refresh failed.</strong> {refreshError} Any figures shown are from the last successful load.
          {!historical && <button className="button secondary" onClick={() => setHistorical(true)}>Open verified history (read-only)</button>}</div>}
        {error && <div className="error" role="alert"><strong>Operation not confirmed.</strong> {error}<button onClick={() => setError(null)} aria-label="Dismiss error">×</button></div>}
        {!workspace && !error && !refreshError && <div className="loading"><div className="spinner" />Connecting to the authenticated workspace…</div>}
        {workspace && view === 'dashboard' && <>
          <div className="dashboard-heading">
            <img className="dashboard-landscape" src={fjordPhoto} alt="" width={740} height={740} fetchPriority="high" />
            <div className="dashboard-hero-copy"><span className="dashboard-kicker">Act before supply runs short</span><h1 ref={viewHeading} tabIndex={-1}>Shortage prevention</h1><p>{sourceBlocked ? 'Recorded stock and its original forecast. Current availability is not confirmed.' : 'Stock at the snapshot. Evidence-led warnings for the weeks ahead. Decisions remain yours.'}</p>
              <div className="dashboard-heading-actions"><button className="button primary" onClick={() => setView('forecasts')}>View forecasts <Icon name="arrow" /></button><button className="button secondary" onClick={() => void act(refresh)} disabled={busy}><Icon name="refresh" />{busy ? 'Updating…' : 'Refresh'}</button><span>{lastRefresh ? `Updated ${lastRefresh.toLocaleTimeString('en-GB')}` : 'Not synchronised'}</span></div>
            </div>
            <div className="dashboard-hero-assurance"><div className="hero-review-note"><Icon name="shield" /><span><strong>Staff review comes first</strong><small>No automated orders or messages</small></span></div></div>
          </div>
          {summary && <ExecutiveOverview summary={summary} stale={sourceBlocked}
            onIssue={issue => issue.caseId ? setView('cases', issue.medicineId, issue.caseId) : openForecast(issue.medicineId)}
            onCases={() => setView('cases')} onSimulations={() => setView('simulations')} />}
          <DashboardStock medicines={medicines} onForecast={openForecast} />
        </>}
        {view === 'simulations' && <div className="view-heading"><div><span className="dashboard-kicker">Separate assumptions. Clear comparisons.</span><h1 ref={viewHeading} tabIndex={-1}>Simulations</h1><p>Explore hypothetical disruptions in Fabric without changing the operational baseline.</p></div></div>}
        <div hidden={view !== 'simulations'}><ScenarioPlanningPage workspace={workspace} active={view === 'simulations'} stale={sourceBlocked} onCase={openCase} /></div>
        {view === 'news' && <div className="view-heading"><div><span className="dashboard-kicker">Watch the wider supply picture</span><h1 ref={viewHeading} tabIndex={-1}>News</h1><p>Recent reports and potential signals for the medical supply chain.</p></div></div>}
        <div hidden={view !== 'news'}><NewsPage active={view === 'news'} /></div>
        {workspace && view === 'forecasts' && <>
          <div className="view-heading"><div><span className="dashboard-kicker">Plan ahead with confidence</span><h1 ref={viewHeading} tabIndex={-1}>Forecast explorer</h1><p>Projected stock, planned deliveries and the assumptions behind them.</p></div><button className="button secondary" onClick={() => void act(refresh)} disabled={busy}><Icon name="refresh" />{busy ? 'Updating…' : 'Refresh data'}</button></div>
          {missingMedicine ? <div className="error" role="alert"><strong>Medicine not found.</strong> The requested medicine is not in this workspace. {medicines[0] && <button className="button secondary" onClick={() => openForecast(medicines[0].id)}>Show available medicines</button>}</div> :
          <AvailabilityOverview medicines={medicines} cases={cases} selected={selectedMedicine} busy={busy || sourceBlocked} horizon={horizon} onHorizon={setHorizon}
            onSelect={id => { openForecast(id); setNote(''); }}
            onAssess={id => { const existing = cases.find(item => item.product.code === id); if (existing) { openCase(existing); return; } void act(async () => { const item = await createCase(scenario, id, workspace.dataSource?.releaseId); setView('cases', id, item.id); }); }} />}
        </>}
        {workspace && view === 'cases' && <>
          <div className="view-heading"><div><span className="dashboard-kicker">Your expertise. Every decision.</span><h1 ref={viewHeading} tabIndex={-1}>Shortage cases</h1><p>Investigate the evidence. Review the proposal. Record your decision.</p></div><div className="view-heading-actions"><span className="cases-view-count">{cases.length} {cases.length === 1 ? 'case' : 'cases'}</span><button className="button secondary" onClick={() => void act(refresh)} disabled={busy}><Icon name="refresh" />{busy ? 'Updating…' : 'Refresh data'}</button></div></div>
          {selected && !current && !busy && <div className="error" role="alert"><strong>Case not found.</strong> The requested case is not in this workspace. Choose another case below.</div>}
          <div className="operations-grid">
              <section className="panel case-panel" aria-labelledby="cases-title"><div className="panel-header"><h2 id="cases-title">Shortage cases</h2><span className="count">{cases.length}</span></div>
                <details className="demo-controls"><summary>Add a sample case</summary><div className="new-case"><label htmlFor="medicine">Choose medicine</label><select id="medicine" value={newMedicine} onChange={event => setNewMedicine(event.target.value)} disabled={busy || sourceBlocked}>{medicines.map(item => <option key={item.id} value={item.id}>{item.product.name} · {item.product.strength}</option>)}</select><label htmlFor="scenario">Case source</label><select id="scenario" value={scenario} onChange={event => setScenario(event.target.value)} disabled={busy || sourceBlocked}>{workspace.scenarios.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}</select><p>{workspace.scenarios.find(item => item.id === scenario)?.description}</p><button className="button primary" disabled={busy || sourceBlocked || !scenario || !newMedicine} onClick={() => void act(async () => { const item = await createCase(scenario, newMedicine, workspace.dataSource?.releaseId); setView('cases', newMedicine, item.id); })}>+ Add case</button></div></details>
                <div className="case-list">{cases.length === 0 && <div className="empty">No cases have been assessed. Choose a medicine above to begin.</div>}{cases.map(item => <button key={item.id} aria-pressed={selected === item.id} className={selected === item.id ? 'case-card selected' : 'case-card'} onClick={() => openCase(item)}><div className="row"><span className="case-code">{item.product.code}</span><Badge status={item.status} /></div><strong>{item.product.name}</strong><span>{item.product.strength} · {item.product.formulation}</span><div className="row case-meta"><span>{item.stock.daysCover.toFixed(1)} days cover</span><span>v{item.version}</span></div></button>)}</div>
              </section>
              <div className="case-workspace">{current ? <CaseWorkspace item={current} busy={busy || sourceBlocked} note={note} setNote={setNote} act={act} datasetReleaseId={workspace.dataSource?.releaseId} /> : <section className="panel welcome"><span className="eyebrow">Case review</span><h2>Select a case to get started</h2><p>Stock information, supply alternatives and draft messages appear here. Review the evidence before recording a decision.</p><p className="muted">Demonstration only. Nothing is ordered or sent.</p></section>}</div>
          </div>
        </>}
        {view === 'not-found' && <section className="panel welcome"><h1 ref={viewHeading} tabIndex={-1}>Page not found</h1><p>This workspace page does not exist.</p><button className="button primary" onClick={() => setView('dashboard')}>Return to dashboard</button></section>}
        {workspace && <div hidden={sourceBlocked}><SupplyChat medicines={medicines} selectedMedicineId={selectedMedicine} /></div>}
        <footer><span>SupplyGuard / Medicine supply operations</span><span>Demonstration · Human approval required</span></footer>
      </div>
    </main>
  </div>;
}

function GuardMark() {
  const clipId = useId();
  const shield = 'M24 2 44 10v16c0 11-8 19-20 26C12 45 4 37 4 26V10Z';
  return <svg className="brand-mark" viewBox="0 0 48 54" aria-hidden="true">
    <defs><clipPath id={clipId}><path d={shield} /></clipPath></defs>
    <g clipPath={`url(#${clipId})`}>
      <path className="brand-flag-field" d={shield} />
      <path className="brand-flag-border" d="M19 0v54M0 22h48" />
      <path className="brand-flag-cross" d="M19 0v54M0 22h48" />
    </g>
    <path className="brand-shield" d={shield} />
  </svg>;
}

function AccountIdentity({ workspace }: { workspace: Workspace | null }) {
  const mode = workspace?.runtime.profile === 'Azure Live' ? 'entra'
    : workspace?.runtime.profile === 'Local Development + Replay' ? 'replay' : 'unknown';
  const label = mode === 'entra' ? 'Microsoft Entra ID' : mode === 'replay' ? 'Local development session' : 'Identity not confirmed';
  const detail = mode === 'entra' ? 'Tenant-restricted sign-in'
    : mode === 'replay' ? 'Replay identity; Entra ID sign-in is on the hosted app' : 'Waiting for account information';
  return <section className="account-identity" aria-label="Current account">
    <div className="account-avatar" aria-hidden="true">{workspace?.user.name.trim().slice(0, 1).toUpperCase() ?? '?'}</div>
    <div className="account-details"><strong>{workspace?.user.name ?? 'Connecting to workspace'}</strong>{workspace?.user.email && <span>{workspace.user.email}</span>}</div>
    <div className={`identity-status ${mode}`} data-authentication={mode}><span className="identity-badge"><Icon name={mode === 'entra' ? 'shield' : 'info'} />{label}</span><small>{detail}</small></div>
  </section>;
}

type IconName = 'shield' | 'overview' | 'stock' | 'cases' | 'refresh' | 'info' | 'warning' | 'check' | 'document' | 'arrow' | 'news';

function Icon({ name }: { name: IconName }) {
  const paths: Record<IconName, React.ReactNode> = {
    shield: <><path d="m12 3 8 3v6c0 5-8 9-8 9s-8-4-8-9V6z" /><path d="m8 12 3 3 5-6" /></>,
    overview: <><rect x="3" y="3" width="7" height="7" rx="1.5" /><rect x="14" y="3" width="7" height="7" rx="1.5" /><rect x="3" y="14" width="7" height="7" rx="1.5" /><rect x="14" y="14" width="7" height="7" rx="1.5" /></>,
    stock: <><path d="m12 3 9 5v9l-9 5-9-5V8zM3 8l9 5 9-5M12 13v9M7.5 5.5l9 5" /></>,
    cases: <><rect x="5" y="5" width="14" height="16" rx="2" /><rect x="9" y="3" width="6" height="4" rx="1" /><path d="M9 12h6M9 16h4" /></>,
    refresh: <><path d="M20 7v5h-5M4 17v-5h5" /><path d="M6 6a8 8 0 0 1 14 6M18 18A8 8 0 0 1 4 12" /></>,
    info: <><circle cx="12" cy="12" r="9" /><path d="M12 11v6M12 7v.1" /></>,
    warning: <><path d="m12 3 10 18H2zM12 9v5M12 17v.1" /></>,
    check: <><circle cx="12" cy="12" r="9" /><path d="m8 12 3 3 5-6" /></>,
    document: <><path d="M14 3H5v18h14V8zM14 3v5h5M8 12h8M8 16h6" /></>,
    news: <><path d="M5 4h16v15a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8h2zM5 8v11a2 2 0 0 0 2 2" /><path d="M9 8h8M9 12h8M9 16h3M15 16h2" /></>,
    arrow: <><path d="M5 12h14M13 6l6 6-6 6" /></>,
  };
  return <svg className="icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">{paths[name]}</svg>;
}

function DashboardStock({ medicines, onForecast }: { medicines: Workspace['medicines']; onForecast: (id: string) => void }) {
  const [search, setSearch] = useState('');
  const filtered = medicines.filter(item => `${item.product.name} ${item.product.code}`.toLowerCase().includes(search.toLowerCase()));
  return <details className="stock-disclosure">
    <summary><strong>Medicine stock</strong><span>{medicines.length} medicines · detailed stock figures and forecasts</span></summary>
    <section className="panel dashboard-stock-panel" aria-labelledby="stock-snapshot-title">
      <div className="dashboard-panel-heading"><h2 id="stock-snapshot-title">Medicine stock</h2><span className="count">{medicines.length} monitored</span></div>
      <label htmlFor="stock-search">Find a medicine</label><input id="stock-search" type="search" value={search} onChange={event => setSearch(event.target.value)} />
      <div className="dashboard-stock-head" aria-hidden="true"><span>Medicine / strength</span><span>Available</span><span>Days of cover</span><span>Forecast signal</span></div>
      {medicines.length === 0 ? <p className="empty">No synthetic medicine snapshots are available.</p> : <div className="dashboard-stock-list" role="group" aria-label="Medicine stock overview">
        {filtered.length === 0 && <p className="empty">No medicines match your search.</p>}
        {filtered.map(item => {
          const coverDays = item.stock.dailyDemand > 0 ? item.stock.onHand / item.stock.dailyDemand : Number.POSITIVE_INFINITY;
          const shortage = item.outlook.forecast.find(week => week.netStock <= 0);
          const risk = shortage && shortage.week <= 8 ? 'high' : shortage ? 'moderate' : 'low';
          return <button key={item.id} type="button" className="dashboard-stock-row" onClick={() => onForecast(item.id)} aria-label={`${item.product.name}, ${item.stock.onHand.toLocaleString('en-GB')} units available, ${Number.isFinite(coverDays) ? `${coverDays.toFixed(1)} days stock cover` : 'no current usage'}, ${shortage ? `forecast shortage in ${shortage.week} weeks` : 'no forecast shortage in 26 weeks'}. Open forecast.`}>
            <span className="dashboard-medicine"><strong>{item.product.name}</strong><small>{item.product.code} · {item.product.strength}</small></span>
            <span className="dashboard-cell" data-label="Available"><strong>{item.stock.onHand.toLocaleString('en-GB')}</strong><small>units</small></span>
            <span className="dashboard-cell" data-label="Stock cover"><strong>{Number.isFinite(coverDays) ? coverDays.toFixed(1) : '—'}</strong><small>{Number.isFinite(coverDays) ? 'days' : 'no usage'}</small></span>
            <span className="dashboard-risk" data-label="Forecast"><Badge status={risk} /><small>{shortage ? `In ${shortage.week} weeks` : 'No shortfall'}</small><Icon name="arrow" /></span>
          </button>;
        })}
      </div>}
      {medicines.length > 0 && <div className="dashboard-ledger-footer"><p>Stock cover excludes deliveries; forecast signals include them.</p><button type="button" className="text-link" onClick={() => onForecast(medicines[0].id)}>Explore forecasts <Icon name="arrow" /></button></div>}
    </section>
  </details>;
}

function AvailabilityOverview({ medicines, cases, selected, busy, horizon, onHorizon, onSelect, onAssess }: { medicines: Workspace['medicines']; cases: SupplyCase[]; selected: string | null; busy: boolean; horizon: number; onHorizon: (value: number) => void; onSelect: (id: string) => void; onAssess: (id: string) => void }) {
  const current = medicines.find(item => item.id === selected) ?? medicines[0];

  return <section className="panel availability-panel" aria-labelledby="availability-title">
    <div className="availability-heading">
      <div><span className="eyebrow">LONG-RANGE EARLY WARNING</span><h2 id="availability-title">Stock and shortage outlook</h2><p>See recorded stock, projected usage and when assumed deliveries may no longer meet demand relative to the snapshot.</p></div>
      <span className="pill neutral">Synthetic case data</span>
    </div>
    {medicines.length === 0 ? <div className="empty">No synthetic medicine snapshots are available.</div> : <>
      <div className="availability-content">
      <div className="availability-list" role="group" aria-label="Medicine stock snapshots">
        <div className="availability-guide"><strong>Today vs the weeks ahead</strong><p>Stock lasts assumes no more deliveries. Forecast shortage includes planned deliveries and changing demand, so it can be much later.</p></div>
        <div className="availability-columns" aria-hidden="true"><span>Medicine</span><span>Available now</span><span>Stock lasts</span><span>Forecast shortage</span></div>
        {medicines.map(item => {
          const coverDays = item.stock.dailyDemand > 0 ? item.stock.onHand / item.stock.dailyDemand : Number.POSITIVE_INFINITY;
          const shortage = item.outlook.forecast.find(week => week.netStock <= 0);
          const risk = shortage && shortage.week <= 8 ? 'high' : shortage ? 'moderate' : 'low';
          const isSelected = item.id === current?.id;
          return <button key={item.id} type="button" aria-pressed={isSelected} className={`availability-row${isSelected ? ' selected' : ''}`} onClick={() => onSelect(item.id)}>
            <span className="medicine-name"><span className="medicine-icon" aria-hidden="true">Rx</span><span><strong>{item.product.name}</strong><small>{item.product.code} · {item.product.strength}</small></span></span>
            <span className="availability-amount" data-label="Available now"><strong>{item.stock.onHand.toLocaleString('en-GB')} units</strong><small>{item.stock.dailyDemand.toLocaleString('en-GB')} units used each day</small></span>
            <span className="availability-cover" data-label="Stock lasts"><strong>{Number.isFinite(coverDays) ? `${coverDays.toFixed(1)} days` : 'No current usage'}</strong><small>without deliveries</small></span>
            <span className="availability-risk" data-label="Forecast shortage"><Badge status={risk} /><small>{shortage ? `In ${shortage.week} weeks` : 'None in 26 weeks'}</small></span>
          </button>;
        })}
        <div className="availability-footnote"><strong>Warning key:</strong> High = forecast shortage within 8 weeks; Moderate = within 9–26 weeks; Low = none within 26 weeks. These are timing categories, not clinical severity or probabilities. Select a medicine for the calculation and charts. All figures are synthetic inventory units, not milligrams, patient counts or prescribing doses.</div>
        <PortfolioChart medicines={medicines} selected={current?.id ?? null} horizon={horizon} onHorizon={onHorizon} onSelect={onSelect} />
      </div>
      {current && <StockRunway item={current} horizon={horizon} onHorizon={onHorizon} busy={busy} assessed={cases.some(item => item.product.code === current.id)} onAssess={onAssess} />}
    </div></>}
  </section>;
}

const medicineColours = ['#a3432a', '#356a70', '#725583', '#8b641c', '#355b96', '#4f6c3c'];

function PortfolioChart({ medicines, selected, horizon, onHorizon, onSelect }: { medicines: Workspace['medicines']; selected: string | null; horizon: number; onHorizon: (value: number) => void; onSelect: (id: string) => void }) {
  const series = medicines.map(item => [item.stock.onHand, ...item.outlook.forecast.slice(0, horizon).map(week => week.netStock)]);
  const min = Math.min(0, ...series.flat());
  const max = Math.max(1, ...series.flat());
  const x = (week: number) => 65 + week / horizon * 790;
  const y = (units: number) => 28 + (max - units) / (max - min) * 220;
  return <section className="portfolio-outlook" aria-label="All medicines stock forecast">
    <div className="portfolio-heading"><div><h3>All medicines: expected stock balance</h3><p>One coloured line per medicine. Click a medicine below or in the stock list for its own details and stock-duration chart.</p></div>
      <label className="forecast-horizon">Show the next<select value={horizon} onChange={event => onHorizon(Number(event.target.value))}><option value={13}>3 months (13 weeks)</option><option value={26}>6 months (26 weeks)</option></select></label>
    </div>
    <svg className="portfolio-chart" viewBox="0 0 900 290" role="img" aria-label={`Projected stock balances for all ${medicines.length} medicines over ${horizon} weeks, including planned deliveries`}>
      <title>Each coloured line shows one medicine's stock plus planned deliveries minus forecast usage</title>
      <rect className="forecast-warning-window" x={x(6)} y={28} width={x(8) - x(6)} height={220} />
      {[min, ...(min < 0 ? [0] : []), max].map((value, index) => <g key={index}><line className="chart-grid" x1={65} x2={855} y1={y(value)} y2={y(value)} /><text className="chart-label" x={57} y={y(value) + 4} textAnchor="end">{Math.round(value).toLocaleString('en-GB')}</text></g>)}
      <line className="chart-stockout" x1={65} x2={855} y1={y(0)} y2={y(0)} />
      {medicines.map((item, index) => <polyline key={item.id} fill="none" stroke={medicineColours[index % medicineColours.length]} strokeWidth={item.id === selected ? 4 : 2.5} strokeDasharray={index % 2 ? '9 4' : undefined} strokeLinejoin="round" points={series[index].map((units, week) => `${x(week)},${y(units)}`).join(' ')}><title>{item.product.name}{item.id === selected ? ' (selected)' : ''}</title></polyline>)}
      {[[0, 'Now'], [6, '6 weeks'], [8, '8 weeks'], [horizon, `${horizon} weeks`]].map(([week, label]) => <text className="chart-label" key={label} x={x(Number(week))} y={274} textAnchor="middle">{label}</text>)}
    </svg>
    <div className="medicine-legend" role="group" aria-label="Choose medicine details">{medicines.map((item, index) => <button key={item.id} type="button" aria-pressed={item.id === selected} onClick={() => onSelect(item.id)}><span aria-hidden="true" style={{ background: medicineColours[index % medicineColours.length] }} /><strong>{item.product.name}</strong>{item.id === selected && <small>Selected</small>}</button>)}</div>
    <p className="runway-note">Vertical axis: inventory units remaining, or unmet units below the red zero line. Amber shading marks weeks 6–8. Quantities differ by medicine; these lines do not compare doses or clinical importance. All lines include planned deliveries, with no uncertainty bands shown here.</p>
  </section>;
}

function StockRunway({ item, horizon, onHorizon, busy, assessed, onAssess }: { item: Workspace['medicines'][number]; horizon: number; onHorizon: (value: number) => void; busy: boolean; assessed: boolean; onAssess: (id: string) => void }) {
  const outlook = item.outlook;
  const future = outlook.forecast.slice(0, horizon);
  const shortage = future.find(week => week.netStock <= 0);
  const stressed = future.find(week => week.stockLow <= 0);
  const portfolioShortage = outlook.forecast.find(week => week.netStock <= 0);
  const risk = item.stock.onHand <= 0 || portfolioShortage && portfolioShortage.week <= 3 ? 'high'
    : portfolioShortage && portfolioShortage.week <= 8 ? 'moderate' : 'low';
  const coverDays = item.stock.dailyDemand > 0 ? item.stock.onHand / item.stock.dailyDemand : null;
  const nextDelivery = future.find(week => week.plannedReceipts > 0);
  const units = (value: number) => value.toLocaleString('en-GB', { maximumFractionDigits: 0 });
  const date = (value: string) => new Date(value).toLocaleDateString('en-GB', { day: 'numeric', month: 'short' });
  const snapshotDays = coverDays !== null ? Math.ceil(coverDays) + 1 : 7;
  const snapshotStock = Array.from({ length: snapshotDays + 1 }, (_, day) => Math.max(0, item.stock.onHand - item.stock.dailyDemand * day));

  return <div className="runway-card" aria-label={`Stock runway for ${item.product.name}`}>
    <div className="runway-heading"><div><span className="eyebrow">SELECTED MEDICINE</span><h3>{item.product.name}</h3><p>{item.product.code} · {item.product.formulation}</p></div><Badge status={risk} /></div>
    <dl className="stock-explainer">
      <div><dt>Recorded on-hand stock</dt><dd>{units(item.stock.onHand)} <small>units at the snapshot</small></dd></div>
      <div><dt>Daily demand at snapshot</dt><dd>{units(item.stock.dailyDemand)} <small>units requested each day</small></dd></div>
      <div><dt>Stock lasts without deliveries</dt><dd>{coverDays !== null ? coverDays.toFixed(1) : 'No current usage'} <small>{coverDays !== null ? 'days at current usage' : 'no depletion at this rate'}</small></dd></div>
      <div><dt>Next planned delivery</dt><dd>{nextDelivery ? units(nextDelivery.plannedReceipts) : 'None'} <small>{nextDelivery ? `units in week ending ${date(nextDelivery.weekEnding)}` : 'in the selected period'}</small></dd></div>
    </dl>
    <p className="stock-calculation">{coverDays !== null ? `${units(item.stock.onHand)} units in stock ÷ ${units(item.stock.dailyDemand)} units requested each day = ${coverDays.toFixed(1)} days of supply if no deliveries arrive.` : 'With no daily demand, this stock does not deplete at the snapshot rate.'} This is the recorded snapshot, not the receipt-aware forecast below.</p>
    <h4>Stock-only cover: {item.product.name}</h4>
    <div className="snapshot-chart"><OutlookChart title={`Daily stock remaining for ${item.product.name}, with no further deliveries`} values={snapshotStock} lower={snapshotStock} upper={snapshotStock} labels={[[0, 'Snapshot'], [snapshotDays, `Day ${snapshotDays}`]]} /></div>
    <p className="runway-note">{coverDays !== null ? `Recorded stock alone covers about ${coverDays.toFixed(1)} days at the snapshot demand rate. ` : 'Stock remains unchanged at the recorded zero-demand rate. '}This small chart excludes all future deliveries. The weekly forecast below cannot rule out shortages between deliveries.</p>
    <label className="forecast-horizon">Forecast horizon<select value={horizon} onChange={event => onHorizon(Number(event.target.value))}><option value={13}>3 months (13 weeks)</option><option value={26}>6 months (26 weeks)</option></select></label>
    <div className="runway-callout"><strong>{shortage ? `Shortfall in week ${shortage.week} from snapshot · week ending ${date(shortage.weekEnding)}` : `No forecast shortfall in this ${horizon}-week projection`}</strong><span>{shortage ? `By that week's end, forecast demand exceeds recorded stock and planned deliveries by about ${units(Math.ceil(-shortage.netStock))} units. ` : 'Planned deliveries are sufficient to meet the central demand forecast at each week end. '}{stressed ? `If demand is higher, the first shortfall could be in week ${stressed.week}. ` : ''}This is a synthetic scenario, not a guaranteed outcome; shortages within a week remain possible.</span></div>
    <h4>Will stock and deliveries meet demand?</h4>
    <p className="runway-note">Each week: previous balance + planned deliveries − forecast usage. Above zero: units remaining. At zero: no spare stock. Below zero: units needed but not supplied.</p>
    <OutlookChart title={`Projected net stock for ${item.product.name}`} values={[item.stock.onHand, ...future.map(week => week.netStock)]}
      lower={[item.stock.onHand, ...future.map(week => week.stockLow)]} upper={[item.stock.onHand, ...future.map(week => week.stockHigh)]}
      warningWindow labels={[[0, 'Snapshot'], [6, '6 weeks'], [8, '8 weeks'], [horizon, `${horizon} weeks`]]} />
    <p className="runway-note">Highlighted: 6–8-week warning window. Below zero = cumulative unmet units, not physical negative stock. Stock shading is a stress envelope, not a probability.</p>
    {item.planning && <details className="forecast-evidence"><summary>Dated supply signals and receipt assumptions</summary>
      <p>{item.planning.mitigationLeadTimeBasis}</p>
      {item.planning.signals.length ? item.planning.signals.map(signal => <div key={signal.id}><strong>{signal.summary}</strong>
        <p>Known {date(signal.knownAt)}; effective {date(signal.effectiveFrom)} to {date(signal.effectiveUntil)}.
          Receipt factor {signal.receiptFactor}; demand multiplier {signal.demandMultiplier}.</p></div>)
        : <p>No dated disruption notice is recorded for this medicine. Conditional replenishment is not a supplier guarantee.</p>}
      <table><caption>Dated receipts used in the projection. Assumed receipts are not confirmed orders.</caption><thead><tr><th>Expected at</th><th>Units</th><th>Evidence</th></tr></thead>
        <tbody>{item.planning.receipts.map(receipt => <tr key={receipt.id}><td>{date(receipt.expectedAt)}</td><td>{units(receipt.units)}</td><td>{receipt.status === 'confirmed' ? 'Supplier-confirmed' : 'Assumed replenishment'}</td></tr>)}</tbody></table>
    </details>}
    <details className="forecast-evidence"><summary>Forecast evidence, deliveries and limitations</summary>
      <h4>Units needed each week: history and forecast</h4>
      <p>Left of Now: {outlook.history.length} weeks of recorded generated usage. Right of Now: estimated future usage. A rising line means more units are expected to be needed each week.</p>
      <OutlookChart title={`Weekly demand history and forecast for ${item.product.name}`} values={[...outlook.history.map(week => week.demand), ...future.map(week => week.demand)]}
        lower={[...outlook.history.map(week => week.demand), ...future.map(week => week.demandLow)]}
        upper={[...outlook.history.map(week => week.demand), ...future.map(week => week.demandHigh)]} split={outlook.history.length - 1}
        labels={[[0, `${outlook.history.length - 1} weeks ago`], [outlook.history.length - 1, 'Now'], [outlook.history.length - 1 + horizon, `In ${horizon} weeks`]]} />
      <div className="chart-legend"><span><i className="legend-stock" />History / fitted forecast</span><span>Shading: demand range estimate</span></div>
      <p>Method: {outlook.method}. Weekly demand change: {outlook.weeklyTrend.toLocaleString('en-GB')} units/week. History window: {date(outlook.history[0].weekEnding)} to {date(outlook.asOf)}.</p>
      <p>Rolling-origin backtest: lower weighted absolute percentage error is better. Baseline repeats the last observed weekly demand. Each fit uses only observations before its test origin.</p>
      <table><thead><tr><th>Ahead</th><th>Tests</th><th>Fitted error</th><th>Baseline error</th></tr></thead><tbody>{outlook.backtests.map(test => <tr key={test.horizonWeeks}><td>{test.horizonWeeks} weeks</td><td>{test.origins}</td><td>{test.modelWape}%</td><td>{test.baselineWape}%</td></tr>)}</tbody></table>
      <p>{outlook.limitations} This is a small statistical learning demonstrator, not a validated clinical or production forecasting system. New dataset-bound case assessments use this same receipt-aware projection; historical cases keep their original evidence.</p>
      <div className="table-scroll"><table><caption>Weekly forecast, all quantities in inventory units. A negative balance means unmet demand.</caption><thead><tr><th>Week ending</th><th>Expected usage</th><th>Planned deliveries</th><th>End-of-week balance</th></tr></thead><tbody>{future.map(week => <tr key={week.week}><td>{week.week} · {date(week.weekEnding)}</td><td>{Math.round(week.demand)}</td><td>{week.plannedReceipts}</td><td>{Math.round(week.netStock)}</td></tr>)}</tbody></table></div>
      <h4>Synthetic historical observations</h4><div className="table-scroll"><table><thead><tr><th>Week ending</th><th>Demand</th><th>Receipts</th><th>Supplier lead</th></tr></thead><tbody>{outlook.history.map(week => <tr key={week.weekEnding}><td>{date(week.weekEnding)}</td><td>{week.demand}</td><td>{week.receivedUnits}</td><td>{week.supplierLeadDays}d</td></tr>)}</tbody></table></div>
    </details>
    <p className="runway-note">A new case pins this published outlook and source fingerprint for supplier review. It does not approve an intervention or modify this baseline.</p>
    <button className="button primary assess-button" type="button" disabled={busy} onClick={() => onAssess(item.id)}>{assessed ? 'Review existing medicine case' : 'Create a risk assessment'}</button>
  </div>;
}

function OutlookChart({ title, values, lower, upper, labels, split, warningWindow }: { title: string; values: number[]; lower: number[]; upper: number[]; labels: [number, string][]; split?: number; warningWindow?: boolean }) {
  const min = Math.min(0, ...lower);
  const max = Math.max(1, ...upper);
  const x = (index: number) => 54 + index / (values.length - 1) * 528;
  const y = (value: number) => 18 + (max - value) / (max - min) * 175;
  const points = (numbers: number[]) => numbers.map((value, i) => `${x(i)},${y(value)}`).join(' ');
  const band = `${points(upper)} ${lower.map((value, i) => `${x(i)},${y(value)}`).reverse().join(' ')}`;
  const ticks = min < 0 ? [min, 0, max] : [0, max / 2, max];
  return <svg className="runway-chart" viewBox="0 0 610 230" role="img" aria-label={title}>
    <title>{title}</title>
    {warningWindow && <rect className="forecast-warning-window" x={x(6)} y={18} width={x(8) - x(6)} height={175} />}
    {ticks.map((tick, i) => <g key={i}><line className="chart-grid" x1={54} x2={582} y1={y(tick)} y2={y(tick)} /><text className="chart-label" x={48} y={y(tick) + 4} textAnchor="end">{Math.round(tick).toLocaleString('en-GB')}</text></g>)}
    <polygon className="forecast-band" points={band} />
    <line className={warningWindow ? 'chart-stockout' : 'chart-grid'} x1={54} x2={582} y1={y(0)} y2={y(0)} />
    {split !== undefined && <line className="chart-grid" x1={x(split)} x2={x(split)} y1={18} y2={193} />}
    <polyline className="chart-line" points={points(values)} />
    {labels.map(([index, text]) => <text key={text} className="chart-label" x={x(index)} y={219} textAnchor="middle">{text}</text>)}
  </svg>;
}

function CaseWorkspace({ item, busy, note, setNote, act, datasetReleaseId }: { item: SupplyCase; busy: boolean; note: string; setNote: (value: string) => void; act: (operation: () => Promise<unknown>) => Promise<void>; datasetReleaseId?: string | null }) {
  const [detailTab, setDetailTab] = useState<'findings' | 'drafts'>('findings');
  const isRunning = running(item);
  const approved = item.approval?.status.toLowerCase() === 'approved';
  const age = Date.now() - Date.parse(item.stock.observedAt);
  const staleEvidence = !Number.isFinite(age) || age < -300000 ||
    (item.scenario !== 'fabric-scenario' && age > 86400000);
  const canInvestigate = !staleEvidence && /^(open|failed)$/i.test(item.status);
  const canReview = !staleEvidence && !!item.proposal && item.status === 'awaitingApproval' && item.approval?.status === 'pending' && !item.receipt;
  return <>
    <section className="panel detail-header">
      <div className="row"><span className="eyebrow">SOURCE-BOUND CASE {item.id.slice(0, 8).toUpperCase()}</span><Badge status={item.status} /></div>
      <h2>{item.title}</h2><p>{item.product.name} · {item.product.strength} · {item.product.formulation} · {item.product.route}</p>
      <div className="stock-strip"><div><small>On hand</small><strong>{item.stock.onHand.toLocaleString('en-GB')} <em>units</em></strong></div><div><small>Daily demand</small><strong>{item.stock.dailyDemand} <em>units</em></strong></div><div><small>Stock cover</small><strong>{item.stock.daysCover.toFixed(1)} <em>days</em></strong></div></div>
      <div className="row"><span className="muted">Stock information updated {fmt(item.stock.observedAt)}</span><button className="button primary" disabled={busy || !canInvestigate || !!item.receipt} onClick={() => void act(() => investigate(item))}>{isRunning ? 'Checking supply risk…' : 'Check shortage risk'}</button></div>
      {item.error && <div className="error" role="alert">{item.error}</div>}
      {staleEvidence && !item.receipt && <p className="callout">This case's stock evidence is stale. Refresh its evidence and reassess before a new investigation or decision. Existing findings are historical.</p>}
    </section>
    <section className="panel">
      <div className="detail-tabs" role="group" aria-label="Case detail view">{(['findings', 'drafts'] as const).map(id => <button key={id} aria-pressed={detailTab === id} className={detailTab === id ? 'active' : ''} onClick={() => setDetailTab(id)}>{id === 'findings' ? 'Recommendation details' : 'Message drafts'}</button>)}</div>
      {detailTab === 'findings' && <div className="findings">
        <div className="findings-metrics"><div><span>Shortage outlook</span><strong>{item.forecast?.risk ?? 'Not assessed'}</strong><small>{item.forecast ? item.forecast.daysUntilStockout === null ? 'No shortfall in the published horizon' : `Projected shortfall: ${item.forecast.daysUntilStockout.toFixed(0)} days. ${item.forecast.method}` : 'Run an assessment for a recommendation'}</small></div><div><span>Priority</span><strong>{item.criticality?.level ?? 'Not assessed'}</strong><small>Operational prioritisation only; not a clinical decision.</small></div></div>
        {item.criticality && <ul className="factors">{item.criticality.factors.map(factor => <li key={factor}>{factor}</li>)}</ul>}
        <h3>Possible supply alternatives</h3>{item.candidates.length === 0 ? <p className="muted">No alternatives checked yet.</p> : <div className="table-scroll"><table><thead><tr><th>Supplier / product</th><th>Compatibility</th><th>Supply</th><th>Decision</th></tr></thead><tbody>{item.candidates.map(candidate => <tr key={candidate.id}><td><strong>{candidate.supplier}</strong><small>{candidate.productCode}</small></td><td>{candidate.strength}<small>{candidate.formulation} · {candidate.route}</small></td><td>{candidate.availableUnits} units<small>{candidate.leadDays} day lead · {fmt(candidate.observedAt)}</small></td><td><Badge status={candidate.eligible ? 'Eligible' : 'Rejected'} /><small>{candidate.reason}</small></td></tr>)}</tbody></table></div>}
        <h3>Suggested regional distribution</h3>{item.allocation.length === 0 ? <p className="muted">No distribution has been suggested yet.</p> : <div className="allocations">{item.allocation.map(row => <div key={row.region}><div className="row"><strong>{row.region}</strong><span>{row.allocated} / {row.demand} units</span></div><div className="bar"><span style={{ width: `${row.demand > 0 ? Math.min(100, row.allocated / row.demand * 100) : 0}%` }} /></div></div>)}</div>}
        <h3>Captured evidence</h3><EvidenceList item={item} />
      </div>}
      {detailTab === 'drafts' && (item.communication ? <div className="draft-grid"><article><div className="row"><h3>English</h3><Badge status="Draft" /></div><p>{item.communication.english}</p></article><article><div className="row"><h3>Norsk</h3><Badge status="Draft" /></div><p lang="nb">{item.communication.norwegian}</p></article><div className="callout">Not sent. Requires clinical and communications review. Professional translation has not been validated.</div></div> : <p className="empty">No communication generated. Nothing has been sent.</p>)}
    </section>
    <section className="panel approval-panel"><div className="panel-header"><h2>Review recommendation</h2><Badge status={item.approval?.status ?? 'No proposal'} /></div>
      {item.proposal ? <><p>{item.proposal.summary}</p><div className="proposal-meta"><span>Review by {fmt(item.proposal.expiresAt)}</span></div>
        <label htmlFor="review-note">Decision note</label><textarea id="review-note" value={note} onChange={event => setNote(event.target.value)} placeholder="Add a short note before recording your decision." maxLength={500} disabled={busy || !canReview} />
        <div className="action-row"><button className="button primary" disabled={busy || !canReview || !note.trim()} onClick={() => void act(() => decide(item, 'approve', note))}>Approve recommendation (demo)</button><button className="button secondary danger-text" disabled={busy || !canReview || !note.trim()} onClick={() => void act(() => decide(item, 'reject', note))}>Do not approve</button><button className="button secondary" disabled={busy || staleEvidence || !approved || !!item.receipt || isRunning} onClick={() => void act(() => execute(item))}>Record simulated action</button></div>
        {item.approval?.by && item.approval.at && <p className="muted">Decision by {item.approval.by} · {fmt(item.approval.at)} · {item.approval.note}</p>}
      </> : <p className="muted">Run an investigation first. A reviewer cannot approve a missing proposal.</p>}
      {item.receipt && <div className="receipt"><strong>✓ Simulated execution receipt</strong><code>{item.receipt.id}</code><span>{fmt(item.receipt.at)} · No real stock movement or external communication.</span></div>}
      <details><summary>Refresh case evidence</summary><p>This loads the configured source's current facts and removes the previous recommendation so it can be reviewed again. The dataset itself is not changed.</p><button className="button secondary" disabled={busy || isRunning || !!item.receipt} onClick={() => void act(() => invalidate(item, datasetReleaseId))}>Refresh from current dataset</button></details>
    </section>
  </>;
}

function Badge({ status }: { status: string }) { return <span className={`pill ${statusTone(status)}`}>{readable(status)}</span>; }
function EvidenceList({ item }: { item: SupplyCase }) { return <div className="evidence-list">{item.evidence.length === 0 ? <p className="muted">No supporting information captured.</p> : item.evidence.map(row => <div key={row.id}><span className="document-icon"><Icon name="document" /></span><div><strong>{row.label}</strong><small>{row.source} · captured {fmt(row.at)}</small></div></div>)}</div>; }
function message(reason: unknown): string { return reason instanceof Error ? reason.message : 'Unexpected failure. Refresh before retrying; no action is confirmed.'; }
