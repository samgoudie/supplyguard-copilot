import { useCallback, useEffect, useId, useReducer, useRef, useState } from 'react';
import type { MouseEvent } from 'react';
import { createCase, decide, getWorkspace, investigate, invalidate, reopenReview } from './api';
import type { SupplyCase, Workspace } from './contracts';
import SupplyChat from './SupplyChat';
import SupplierScorecard from './SupplierScorecard';
import HomeOverview from './HomeOverview';
import ScenarioPlanningPage from './ScenarioPlanningPage';
import NewsPage from './NewsPage';
import type { NewsState } from './NewsPage';
import SupplySignals from './SupplySignals';
import AmbientBackground from './AmbientBackground';
import { updateAgentWorkflow } from './agent-workflow';
import { approvalSummary } from './approval-summary';
import { buildOperationalSummary } from './operational-summary';
import { aiCostReference, estimateAiCostNok, formatAiCostNok, investigationTraceState, isInvestigationRunning } from './investigation-trace';
import { supplierDisplayName } from './supplier-label';
import { readWorkspaceLocation, shouldHandleNavigation, workspacePageHref } from './workspace-navigation';
import './agent-demo.css';
import './medicine-outlook.css';

const fmt = (date: string) => new Date(date).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' });
const readable = (value: string) => value === 'aiHandled' ? 'AI approved' : value === 'open' ? 'Not assessed' : value.replace(/([a-z])([A-Z])/g, '$1 $2').replace(/[-_]/g, ' ');
const running = isInvestigationRunning;
const statusTone = (status: string) => /fail|reject|error|invalid|block|critical|high|stockout/i.test(status) ? 'danger'
  : /pending|review|awaiting|escalat|warning|stale|moderate|medium/i.test(status) ? 'warning'
    : /complet|approved|resolved|passed|ready|simulat|low|aihandled/i.test(status) ? 'success' : 'neutral';
type MainView = 'dashboard' | 'forecasts' | 'cases' | 'agents' | 'simulations' | 'news' | 'chat';
type Theme = 'light' | 'navy' | 'graphite';
export function groupCasesForDisplay(allCases: SupplyCase[], currentCases: SupplyCase[]) {
  const active = currentCases.filter(item => item.status.toLowerCase() !== 'failed');
  return { active, past: allCases.filter(item => !active.includes(item)) };
}
const themes: { id: Theme; label: string }[] = [
  { id: 'light', label: 'Nordic light' },
  { id: 'navy', label: 'Midnight navy' },
  { id: 'graphite', label: 'Warm graphite' },
];
const pageTitles: Record<MainView, string> = { dashboard: 'Overview', forecasts: 'Medicine outlook', cases: 'Shortage cases', agents: 'AI agents', simulations: 'Simulations', news: 'News', chat: 'Ask SupplyGuard' };
const routePages = { dashboard: 'overview', forecasts: 'outlook', cases: 'cases', agents: 'agents', simulations: 'simulations', news: 'news', chat: 'chat' } as const;

export default function App() {
  const [route, setRoute] = useState(() => readWorkspaceLocation(new URL(window.location.href)));
  const [theme, setTheme] = useState<Theme>('navy');
  const [motionPaused, setMotionPaused] = useState(false);
  const [newsState, setNewsState] = useState<NewsState>({ briefing: null, configuration: null, busy: false, error: null });
  const [workspace, setWorkspace] = useState<Workspace | null>(null);
  const [historical, setHistorical] = useState(false);
  const view = route.page === 'overview' ? 'dashboard' : route.page === 'outlook' ? 'forecasts' : route.page;
  const isToolsPage = view === 'simulations' || view === 'news' || view === 'chat';
  const [toolsOpen, setToolsOpen] = useState(isToolsPage);
  const [selected, setSelected] = useState<string | null>(route.caseId);
  const [selectedMedicine, setSelectedMedicine] = useState<string | null>(route.medicineId);
  const [error, setError] = useState<string | null>(null);
  const [refreshError, setRefreshError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [scenario, setScenario] = useState('normal-shortage');
  const [newMedicine, setNewMedicine] = useState('MED-1042');
  const [medicineSearch, setMedicineSearch] = useState('');
  const [note, setNote] = useState('');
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
  useEffect(() => setToolsOpen(isToolsPage), [isToolsPage]);

  const refresh = useCallback(async () => {
    const epoch = ++refreshEpoch.current;
    try {
      const next = await getWorkspace(historical);
      if (!mounted.current || epoch !== refreshEpoch.current) return;
      setWorkspace(next);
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

  const allCases = workspace?.cases ?? [];
  const current = allCases.find(item => item.id === selected);
  const cases = allCases.filter(item => !item.receipt && !['superseded', 'simulated', 'rejected', 'completed', 'expired'].includes(item.status.toLowerCase()));
  const { active: displayedCases, past: historicalCases } = groupCasesForDisplay(allCases, cases);
  const medicines = workspace?.medicines ?? [];
  const recentCases = [...cases].sort((a, b) => Date.parse(b.updatedAt) - Date.parse(a.updatedAt));
  const demoMedicine = selectedMedicine ?? newMedicine;
  const demoCase = current?.product.code === demoMedicine ? current
    : recentCases.find(item => item.product.code === demoMedicine);
  const summary = workspace ? buildOperationalSummary(workspace) : null;
  const missingMedicine = !!workspace && !!selectedMedicine && !medicines.some(item => item.id === selectedMedicine);
  const outlookMedicine = missingMedicine ? undefined : medicines.find(item => item.id === selectedMedicine) ?? medicines[0];
  const outlookCase = outlookMedicine && recentCases.find(item => item.product.code === outlookMedicine.id &&
    (!workspace?.dataSource?.releaseId || item.evidence.some(e => e.source.startsWith(`Generated Fabric dataset ${workspace.dataSource?.releaseId};`))));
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
  function findMedicine(value: string) {
    const query = value.trim().toLocaleLowerCase('en-GB');
    return medicines.find(item => {
      const label = `${item.product.name} · ${item.product.strength} (${item.product.code})`.toLocaleLowerCase('en-GB');
      return label === query || item.product.code.toLocaleLowerCase('en-GB') === query;
    });
  }

  return <div className="app" data-theme={theme}>
    <AmbientBackground paused={motionPaused} />
    <a className="skip-link" href="#main-content">Skip to main content</a>
    <aside className="sidebar" aria-label="SupplyGuard workspace">
      <a className="brand" href={workspacePageHref('overview', selectedMedicine, selected)} onClick={event => followPage(event, 'dashboard')} aria-label="Supply guard home, powered by copilot"><GuardMark /><span>Supply guard<small>powered by copilot</small></span></a>
      <span className="sidebar-label">YOUR WORKSPACE</span>
      <nav aria-label="Main navigation">
        {(['dashboard', 'forecasts', 'cases', 'agents'] as const).map(page => <a key={page} href={workspacePageHref(routePages[page], selectedMedicine, selected)} className={`nav${view === page ? ' active' : ''}`} aria-current={view === page ? 'page' : undefined} onClick={event => followPage(event, page)}><Icon name={page === 'dashboard' ? 'overview' : page === 'forecasts' ? 'stock' : page === 'agents' ? 'spark' : 'cases'} />{pageTitles[page]}</a>)}
        <details className="nav-tools" open={toolsOpen} onToggle={event => setToolsOpen(event.currentTarget.open)}>
          <summary className="nav nav-tools-toggle"><Icon name="document" />Tools</summary>
          <div className="nav-tools-links">
            {(['simulations', 'news', 'chat'] as const).map(page => <a key={page} href={workspacePageHref(routePages[page], selectedMedicine, selected)} className={`nav${view === page ? ' active' : ''}`} aria-current={view === page ? 'page' : undefined} onClick={event => followPage(event, page)}><Icon name={page === 'news' ? 'news' : page === 'chat' ? 'chat' : 'document'} />{pageTitles[page]}</a>)}
          </div>
        </details>
      </nav>
      <div className="sidebar-caption"><strong>Norwegian roots.</strong><span>Decisions led by people.</span></div>
    </aside>
    <header className="masthead">
      <div className="masthead-identity">
        <div className="header-medicine-picker"><label htmlFor="header-medicine">Find a medicine</label><input id="header-medicine" type="search" list="medicine-options" value={medicineSearch} onChange={event => { const value = event.target.value; setMedicineSearch(value); const match = findMedicine(value); if (match) openForecast(match.id); }} onKeyDown={event => { if (event.key === 'Enter') { const match = findMedicine(medicineSearch); if (match) openForecast(match.id); } }} placeholder="Name, strength or code" aria-describedby="medicine-search-help" disabled={!medicines.length} /><datalist id="medicine-options">{medicines.map(item => <option key={item.id} value={`${item.product.name} · ${item.product.strength} (${item.product.code})`} />)}</datalist><span id="medicine-search-help" className="sr-only">Choose a suggestion to open that medicine's forecast, or enter its medicine code.</span></div>
        <div className="workspace-identity"><AccountIdentity workspace={workspace} />{!workspace && <a className="button secondary" href="/auth/login">Sign in with Microsoft</a>}</div>
        <div className="theme-controls">
          {theme !== 'light' && <button className="motion-button" type="button" aria-pressed={motionPaused}
            onClick={() => setMotionPaused(current => !current)}>{motionPaused ? 'Resume motion' : 'Pause motion'}</button>}
          <div className="theme-options" role="group" aria-label="Theme">
            {themes.map(option => <button key={option.id} className="theme-option" type="button" aria-pressed={theme === option.id}
              onClick={() => setTheme(option.id)}>{option.label}</button>)}
          </div>
        </div>
      </div>
    </header>
    <main id="main-content" tabIndex={-1}>
      <div className="page">
        {readOnly && <div className="historical-banner" role="status"><strong>Historical snapshot — read-only.</strong> Stock and projections are tied to the displayed observation date, not current availability. Case-changing actions and new scenario runs are blocked.
          <button className="button secondary" onClick={() => historical ? setHistorical(false) : void act(refresh)}>Check current data</button></div>}
        {refreshError && !error && <div className="error" role="alert"><strong>Workspace refresh failed.</strong> {refreshError} Any figures shown are from the last successful load.
          {!historical && <button className="button secondary" onClick={() => setHistorical(true)}>Open verified history (read-only)</button>}</div>}
        {error && <div className="error" role="alert"><strong>Operation not confirmed.</strong> {error}<button onClick={() => setError(null)} aria-label="Dismiss error">×</button></div>}
        {!workspace && !error && !refreshError && <div className="loading"><div className="spinner" />Connecting to the authenticated workspace…</div>}
        {workspace && view === 'dashboard' && <>
          <div className="dashboard-heading">
            <div className="dashboard-hero-copy"><h1 ref={viewHeading} tabIndex={-1}>Supply overview</h1><p>{sourceBlocked ? 'Recorded stock and its original forecast. Current availability is not confirmed.' : 'Know what needs attention and what to do next.'}</p>
            </div>
            <div className="dashboard-heading-actions"><button className="button primary" onClick={() => setView('forecasts')}><Icon name="stock" />Check a medicine</button><button className="button secondary" onClick={() => setView('agents')}><Icon name="spark" />See AI in action</button><button className="button secondary" onClick={() => void act(refresh)} disabled={busy}><Icon name="refresh" />{busy ? 'Updating…' : 'Refresh'}</button></div>
          </div>
          {summary && <HomeOverview summary={summary} stale={sourceBlocked} onWatchlist={() => setView('forecasts')} onCases={() => setView('cases')} onForecast={openForecast} />}
          <SupplySignals state={newsState} motionPaused={motionPaused} onNews={() => setView('news')} />
        </>}
        {view === 'simulations' && <div className="view-heading"><div><span className="dashboard-kicker">Separate assumptions. Clear comparisons.</span><h1 ref={viewHeading} tabIndex={-1}>Simulations</h1><p>Explore hypothetical disruptions in Fabric without changing the operational baseline.</p></div></div>}
        <div hidden={view !== 'simulations'}><ScenarioPlanningPage workspace={workspace} active={view === 'simulations'} stale={sourceBlocked} onCase={openCase} /></div>
        {view === 'news' && <div className="view-heading"><div><span className="dashboard-kicker">Watch the wider supply picture</span><h1 ref={viewHeading} tabIndex={-1}>News</h1><p>Recent reports and potential signals for the medical supply chain.</p></div></div>}
        <div hidden={view !== 'news'}><NewsPage active={view === 'news'} autoLoad={view === 'dashboard'} onNewsState={setNewsState} /></div>
        {view === 'chat' && <div className="view-heading"><div><span className="dashboard-kicker">Supply-chain questions</span><h1 ref={viewHeading} tabIndex={-1}>Ask SupplyGuard</h1><p>Explore stock, deliveries and forecast assumptions using read-only data.</p></div></div>}
        {workspace && view === 'forecasts' && <>
          <div className="view-heading"><div><h1 ref={viewHeading} tabIndex={-1}>Medicine outlook</h1><p>Choose a medicine to see recorded stock and when supply might run short.</p></div></div>
          {missingMedicine && <p className="error" role="alert">Medicine not found. Choose another medicine below.</p>}
          {medicines.length ? <section className="medicine-outlook" aria-label="Selected medicine outlook">
            <div className="medicine-picker"><label htmlFor="outlook-medicine">Choose a medicine</label>
              <select id="outlook-medicine" value={missingMedicine ? '' : selectedMedicine ?? medicines[0].id} onChange={event => openForecast(event.target.value)}>
                {missingMedicine && <option value="" disabled>Select a medicine</option>}
                {[...medicines].sort((a, b) => a.product.name.localeCompare(b.product.name, 'en-GB')).map(item => <option key={item.id} value={item.id}>{item.product.name} · {item.product.strength} · {item.product.formulation} ({item.product.code})</option>)}
              </select>
            </div>
            {outlookMedicine && <StockRunway key={outlookMedicine.id} item={outlookMedicine} stale={sourceBlocked} complete={summary?.preventionRows.find(row => row.medicineId === outlookMedicine.id)?.forecastComplete === true}
              investigation={outlookCase} onExplain={() => setView('agents', outlookMedicine.id, outlookCase?.id ?? null)} onReview={outlookCase ? () => openCase(outlookCase) : undefined} />}
          </section> : <p className="panel empty">No medicines are available in this snapshot.</p>}
        </>}
        {workspace && view === 'cases' && <>
          <div className="view-heading"><div><span className="dashboard-kicker">Your expertise. Every decision.</span><h1 ref={viewHeading} tabIndex={-1}>Shortage cases</h1><p>Investigate the evidence. Review the proposal. Record your decision.</p></div><div className="view-heading-actions"><span className="cases-view-count">{displayedCases.length} {displayedCases.length === 1 ? 'case' : 'cases'}</span><button className="button secondary" onClick={() => void act(refresh)} disabled={busy}><Icon name="refresh" />{busy ? 'Updating…' : 'Refresh data'}</button></div></div>
          {selected && !current && !busy && <div className="error" role="alert"><strong>Case not found.</strong> The requested case is not in this workspace. Choose another case below.</div>}
          <div className="operations-grid">
              <section className="panel case-panel" aria-labelledby="cases-title"><div className="panel-header"><h2 id="cases-title">Shortage cases</h2><span className="count">{displayedCases.length}</span></div>
                <details className="demo-controls"><summary>Add a sample case</summary><div className="new-case"><label htmlFor="medicine">Choose medicine</label><select id="medicine" value={newMedicine} onChange={event => setNewMedicine(event.target.value)} disabled={busy || sourceBlocked}>{medicines.map(item => <option key={item.id} value={item.id}>{item.product.name} · {item.product.strength}</option>)}</select><label htmlFor="scenario">Case source</label><select id="scenario" value={scenario} onChange={event => setScenario(event.target.value)} disabled={busy || sourceBlocked}>{workspace.scenarios.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}</select><p>{workspace.scenarios.find(item => item.id === scenario)?.description}</p><button className="button primary" disabled={busy || sourceBlocked || !scenario || !newMedicine} onClick={() => void act(async () => { const item = await createCase(scenario, newMedicine, workspace.dataSource?.releaseId); setView('cases', newMedicine, item.id); })}>+ Add case</button></div></details>
                <div className="case-list">{displayedCases.length === 0 && <div className="empty">{cases.length ? 'No other current cases to show.' : 'No cases have been assessed. Choose a medicine above to begin.'}</div>}{displayedCases.map(item => <button key={item.id} aria-pressed={selected === item.id} className={selected === item.id ? 'case-card selected' : 'case-card'} onClick={() => openCase(item)}><div className="row"><span className="case-code">{item.product.code}</span><Badge status={item.status} /></div><strong>{item.product.name}</strong><span>{item.product.strength} · {item.product.formulation}</span><div className="row case-meta"><span>{item.stock.daysCover.toFixed(1)} days cover</span><span>v{item.version}</span></div></button>)}</div>
                {historicalCases.length > 0 && <details className="demo-controls"><summary>Past cases ({historicalCases.length})</summary>{historicalCases.some(item => item.status.toLowerCase() === 'failed') && <p>Failed cases remain current and can be retried.</p>}<div className="case-list">{historicalCases.map(item => <button key={item.id} aria-pressed={selected === item.id} className={selected === item.id ? 'case-card selected' : 'case-card'} onClick={() => openCase(item)}><div className="row"><span className="case-code">{item.product.code}</span><Badge status={item.status} /></div><strong>{item.product.name}</strong><span>{item.title}</span></button>)}</div></details>}
              </section>
              <div className="case-workspace">{current ? <CaseWorkspace item={current} busy={busy || sourceBlocked} sourceBlocked={sourceBlocked} note={note} setNote={setNote} act={act} datasetReleaseId={workspace.dataSource?.releaseId} /> : <section className="panel welcome"><span className="eyebrow">Case review</span><h2>Select a case to get started</h2><p>Stock information, supply alternatives and draft messages appear here. Review the evidence before recording a decision.</p><p className="muted">Demonstration only. Nothing is ordered or sent.</p></section>}</div>
          </div>
        </>}
        {workspace && view === 'agents' && <>
          <section className="agent-hero">
            <div><span className="agent-kicker">Inside the investigation</span><h1 ref={viewHeading} tabIndex={-1}>See the AI at work.</h1><p>Follow a synthetic shortage investigation, from the first signal to a draft for human review.</p></div>
            <div className="agent-hero-fact"><span>Five specialist roles</span><strong>One shared workflow</strong><small>People remain in control of every decision.</small></div>
          </section>
          <AgentDemo workspace={workspace} item={demoCase} busy={busy} sourceBlocked={sourceBlocked}
            medicine={demoMedicine} onMedicine={id => setView('agents', id, null)} scenario={scenario} onScenario={setScenario}
            onSelectCase={item => setView('agents', item.product.code, item.id)} onReview={openCase}
            onRun={() => void act(async () => {
              const item = await createCase(scenario, demoMedicine, workspace.dataSource?.releaseId);
              setView('agents', demoMedicine, item.id);
              await refresh();
              await investigate(item);
            })} />
        </>}
        {view === 'not-found' && <section className="panel welcome"><h1 ref={viewHeading} tabIndex={-1}>Page not found</h1><p>This workspace page does not exist.</p><button className="button primary" onClick={() => setView('dashboard')}>Return to dashboard</button></section>}
        {workspace && <div hidden={view !== 'chat' && sourceBlocked}><SupplyChat medicines={medicines} selectedMedicineId={selectedMedicine} fullPage={view === 'chat'} blocked={sourceBlocked} /></div>}
        <footer><span>SupplyGuard / Medicine supply operations</span></footer>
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

type IconName = 'shield' | 'overview' | 'stock' | 'cases' | 'refresh' | 'info' | 'warning' | 'check' | 'copy' | 'document' | 'arrow' | 'news' | 'spark' | 'chat';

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
    copy: <><rect x="8" y="8" width="12" height="13" rx="2" /><path d="M16 8V5a2 2 0 0 0-2-2H5a2 2 0 0 0-2 2v10a2 2 0 0 0 2 2h3" /></>,
    document: <><path d="M14 3H5v18h14V8zM14 3v5h5M8 12h8M8 16h6" /></>,
    news: <><path d="M5 4h16v15a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8h2zM5 8v11a2 2 0 0 0 2 2" /><path d="M9 8h8M9 12h8M9 16h3M15 16h2" /></>,
    spark: <><path d="m12 3 1.8 5.2L19 10l-5.2 1.8L12 17l-1.8-5.2L5 10l5.2-1.8z" /><path d="m19 15 .8 2.2L22 18l-2.2.8L19 21l-.8-2.2L16 18l2.2-.8z" /></>,
    chat: <><path d="M20 11.5a7.5 7.5 0 0 1-7.5 7.5H6l-3 2v-6a7.5 7.5 0 1 1 17-3.5Z" /><path d="M8 11h.01M12 11h.01M16 11h.01" /></>,
    arrow: <><path d="M5 12h14M13 6l6 6-6 6" /></>,
  };
  return <svg className="icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">{paths[name]}</svg>;
}

const agentRoles = [
  { name: 'Prediction', step: 'Predict', brief: 'Spot emerging risk', action: 'Explain when stock runs out', detail: 'Explains the calculated forecast and supply signals.', tone: 'prediction' },
  { name: 'Criticality', step: 'Assess', brief: 'Review criticality', action: 'Explain why it needs attention', detail: 'Interprets operational priority, not clinical need.', tone: 'criticality' },
  { name: 'Sourcing', step: 'Source', brief: 'Explore alternatives', action: 'Look for another supplier', detail: 'Can select read-only tools to inspect synthetic supplier records.', tone: 'sourcing' },
  { name: 'Allocation', step: 'Allocate', brief: 'Propose a response', action: 'Explain what the stock can cover', detail: 'Explains the rule-based regional distribution.', tone: 'allocation' },
  { name: 'Communication', step: 'Communicate', brief: 'Prepare a draft', action: 'Draft a note for the reviewer', detail: 'Drafts English and Norwegian notes for review.', tone: 'communication' },
] as const;

function AgentWorkflow() {
  const id = useId();
  const [selection, dispatch] = useReducer(updateAgentWorkflow, { pinned: null, hovered: null });
  const active = selection.hovered ?? selection.pinned;

  useEffect(() => {
    if (active === null) return;
    const dismiss = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        dispatch({ type: 'dismiss' });
      }
    };
    window.addEventListener('keydown', dismiss);
    return () => window.removeEventListener('keydown', dismiss);
  }, [active]);

  return <section className="panel agent-flow" aria-labelledby={`${id}-title`}>
    <div className="agent-flow-heading"><h2 id={`${id}-title`}>From signal to decision</h2><span>One coordinated workflow · human oversight</span></div>
    <p className="agent-flow-hint">Hover to preview each role, or select a step to keep its details open.</p>
    <div onPointerLeave={() => dispatch({ type: 'leave' })}>
      <div className="agent-flow-steps">
        {agentRoles.map((role, index) => <button key={role.name} type="button" className={`agent-flow-step agent-role--${role.tone}`}
          aria-controls={`${id}-${role.tone}`} aria-expanded={active === index}
          onPointerEnter={event => { if (event.pointerType !== 'touch') dispatch({ type: 'hover', index }); }}
          onClick={() => dispatch({ type: 'toggle', index })}>
          <strong>{role.step}</strong><small>{role.brief}</small>
        </button>)}
      </div>
      <div className="agent-flow-details">
        {agentRoles.map((role, index) => <div key={role.name} id={`${id}-${role.tone}`}
          className={`agent-flow-detail agent-role--${role.tone}`} hidden={active !== index}>
          <span className="agent-role-number" aria-hidden="true">{String(index + 1).padStart(2, '0')}</span>
          <div><strong>{role.action}</strong><p>{role.name} · {role.detail}</p></div>
        </div>)}
      </div>
    </div>
    <p className="agent-flow-boundary">Forecasts, supplier eligibility and allocation are calculated in code. The AI explains results or drafts text; only Sourcing can select supplier tools.</p>
  </section>;
}

function AgentDemo({ workspace, item, busy, sourceBlocked, medicine, onMedicine, scenario, onScenario, onSelectCase, onReview, onRun }: {
  workspace: Workspace;
  item?: SupplyCase;
  busy: boolean;
  sourceBlocked: boolean;
  medicine: string;
  onMedicine: (value: string) => void;
  scenario: string;
  onScenario: (value: string) => void;
  onSelectCase: (item: SupplyCase) => void;
  onReview: (item: SupplyCase) => void;
  onRun: () => void;
}) {
  const live = workspace.runtime.profile === 'Azure Live';
  const replay = workspace.runtime.profile === 'Local Development + Replay';
  const anotherRunning = workspace.cases.some(running);
  const canRun = !busy && !sourceBlocked && !anotherRunning && (live || replay) && !!medicine && !!scenario;
  const sortedCases = workspace.cases.filter(candidate => candidate.product.code === medicine)
    .sort((a, b) => Date.parse(b.updatedAt) - Date.parse(a.updatedAt));
  return <div className="agent-demo">
    <AgentWorkflow />
    <section className="panel agent-results" aria-labelledby="agent-results-title">
      <div className="agent-results-heading"><div><span className="agent-label">Evidence, not animation</span><h2 id="agent-results-title">Recorded investigation</h2><p>Inspect a saved case to see what was actually recorded.</p></div>
        {item && <button className="button secondary" type="button" onClick={() => onReview(item)}>Open case review <Icon name="arrow" /></button>}</div>
      {sortedCases.length > 0 ? <><label htmlFor="agent-case">Saved case</label><select id="agent-case" value={item?.id ?? ''} onChange={event => {
        const selected = workspace.cases.find(candidate => candidate.id === event.target.value);
        if (selected) onSelectCase(selected);
      }}>{sortedCases.map(candidate => <option key={candidate.id} value={candidate.id}>{candidate.product.name} · {readable(candidate.status).toLowerCase()} · {fmt(candidate.updatedAt)}</option>)}</select>
        {item && <InvestigationTrace item={item} />}</> : <p className="agent-empty">No saved investigations yet. Use the demonstration form below to create a case.</p>}
    </section>
    <div className="agent-demo-grid">
      <section className="panel agent-start" aria-labelledby="agent-start-title">
        <div className="agent-section-top"><span className="agent-label">Try it yourself</span><span className={`agent-mode ${replay ? 'agent-mode--replay' : ''}`}>{live ? 'Azure OpenAI configured' : replay ? 'Replay - no model calls' : 'Runtime not confirmed'}</span></div>
        <h2 id="agent-start-title">Run a demonstration</h2>
        <p>Choose a medicine to create a new synthetic case and start its investigation.</p>
        <form onSubmit={event => { event.preventDefault(); if (canRun) onRun(); }}>
          <div className={`agent-start-fields ${workspace.scenarios.length > 1 ? '' : 'agent-start-fields--single'}`}>
            <div className="agent-start-field">
              <label htmlFor="agent-medicine">Medicine</label>
              <select id="agent-medicine" value={medicine} onChange={event => onMedicine(event.target.value)} disabled={busy || sourceBlocked}>
                {workspace.medicines.map(candidate => <option key={candidate.id} value={candidate.id}>{candidate.product.name} · {candidate.product.strength}</option>)}
              </select>
            </div>
            {workspace.scenarios.length > 1 && <div className="agent-start-field">
              <label htmlFor="agent-scenario">Case source</label>
              <select id="agent-scenario" value={scenario} onChange={event => onScenario(event.target.value)} disabled={busy || sourceBlocked}>
                {workspace.scenarios.map(candidate => <option key={candidate.id} value={candidate.id}>{candidate.name}</option>)}
              </select>
            </div>}
          </div>
          {workspace.scenarios.length === 1 && <p className="agent-source">Source: {workspace.dataSource?.label ?? workspace.scenarios[0]?.name ?? 'Not available'}</p>}
          {live && <p className="agent-source">Configured deployment: {workspace.runtime.deployment} · {workspace.runtime.modelVersion} · {workspace.runtime.geography}</p>}
          <div className="agent-disclosure"><strong>A saved case will be created.</strong> {live ? 'Azure OpenAI calls are metered and may incur charges.' : replay ? 'Replay uses rules and templates, not AI.' : 'The execution profile must be confirmed before a run.'} No orders are placed and no messages are sent.</div>
          {sourceBlocked && <p className="agent-unavailable">A current, verified dataset is required to start a demonstration.</p>}
          {anotherRunning && <p className="agent-unavailable" role="status">An investigation is already running. Wait for it to complete before starting another.</p>}
          <button className="button primary agent-run-button" type="submit" disabled={!canRun}><Icon name="spark" />{busy ? 'Starting investigation…' : 'Run demo investigation'}<Icon name="arrow" /></button>
        </form>
      </section>
    </div>
  </div>;
}

function InvestigationTrace({ item }: { item: SupplyCase }) {
  const state = investigationTraceState(item);
  if (state === 'running') return <div className="trace-summary" role="status"><strong>Investigation in progress</strong>
    <p>Per-specialist progress is not reported. Recorded outputs appear after the whole investigation completes.</p></div>;
  if (state === 'failed') return <div className="trace-summary" role="status"><strong>Investigation failed</strong>
    <p>{item.error || 'The investigation did not complete.'} Individual calls may have occurred, but no completed specialist trace was retained.</p></div>;
  if (state === 'not-started') return <div className="trace-summary"><strong>Investigation not completed</strong>
    <p>This case has no current specialist results. Start its investigation in case review, or create a new demonstration.</p></div>;
  if (state === 'unrecorded') return <div className="trace-summary"><strong>Specialist trace not recorded</strong>
    <p>This case does not contain a complete specialist-level execution record. It cannot demonstrate the current model workflow.</p></div>;

  const live = state === 'live';
  const cost = live ? estimateAiCostNok(item) : null;
  return <div className="investigation-trace">
    <div className="trace-summary"><strong>{live ? 'Azure OpenAI specialist run' : 'Rule-based replay'}</strong>
      <span>{live ? `${item.metrics.modelCalls} model calls · ${item.metrics.toolCalls} supplier-tool calls · ${(item.metrics.inputTokens + item.metrics.outputTokens).toLocaleString('en-GB')} tokens · ${item.metrics.durationMs.toLocaleString('en-GB')} ms` : '0 model calls · 0 supplier-tool calls · 0 tokens'}</span>
      <p>{live ? 'Outputs, usage and tool names are recorded; hidden reasoning, tool arguments and tool results are not.' : 'Replay uses deterministic rules and templates, not artificial intelligence.'}</p>
      {live && <div className="trace-cost">
        <div className="trace-cost-heading"><span>Estimated AI cost</span><strong>{cost === null ? 'Unavailable' : formatAiCostNok(cost)}</strong></div>
        {cost === null ? <p>A complete, consistent usage record and a known model deployment are needed for an estimate.</p> : <>
          <p>Recorded model tokens only; rates retrieved {aiCostReference.retrieved}. Assumes uncached input. Not a bill; other Azure services and tax are excluded.</p>
          <details><summary>How this was estimated</summary>
            <p>{item.metrics.inputTokens.toLocaleString('en-GB')} input and {item.metrics.outputTokens.toLocaleString('en-GB')} output tokens. Assuming GPT-5.4-mini EU Data Zone pay-as-you-go rates: NOK {aiCostReference.inputPerMillionNok} input and NOK {aiCostReference.outputPerMillionNok} output per million tokens. Discounts, caching and currency changes can affect actual charges. <a href="https://learn.microsoft.com/en-us/rest/api/cost-management/retail-prices/azure-retail-prices" target="_blank" rel="noreferrer">About Azure retail prices</a>.</p>
          </details>
        </>}
      </div>}
    </div>
    <div className="trace-specialists">{item.specialists.map(specialist => {
      const role = agentRoles.find(entry => entry.name === specialist.name);
      return <article className={`trace-specialist agent-role--${role?.tone ?? 'unknown'}`} key={specialist.name}>
      <div className="row"><h3>{role?.action ?? specialist.name}</h3><Badge status={specialist.status} /></div>
      <small>{specialist.name} · {live ? 'AI output' : 'Replay output'}</small>
      <p>{specialist.summary || 'No output recorded.'}</p>
      {live && specialist.name === 'Sourcing' && !!specialist.toolsUsed?.length &&
        <p className="trace-tool-outcome"><strong>Supplier records checked.</strong> Read-only lookups; no supplier was contacted.</p>}
      <details className="trace-evidence"><summary>Recorded evidence</summary>
      <dl>
        <div><dt>Execution</dt><dd>{specialist.executionMode || 'Not recorded'}</dd></div>
        {specialist.model && <div><dt>Model deployment</dt><dd>{specialist.model}</dd></div>}
        <div><dt>Observed calls</dt><dd>{specialist.metrics ? `${specialist.metrics.modelCalls} model · ${specialist.metrics.toolCalls} tool` : '0 model · 0 tool'}</dd></div>
        {specialist.metrics && <div><dt>Usage and duration</dt><dd>{(specialist.metrics.inputTokens + specialist.metrics.outputTokens).toLocaleString('en-GB')} tokens · {specialist.metrics.durationMs.toLocaleString('en-GB')} ms</dd></div>}
        {!!specialist.toolsUsed?.length && <div><dt>Tools</dt><dd>{specialist.toolsUsed.join(', ')}</dd></div>}
      </dl>
      </details>
    </article>;
    })}</div>
  </div>;
}

function StockRunway({ item, stale, complete, investigation, onExplain, onReview }: { item: Workspace['medicines'][number]; stale: boolean; complete: boolean; investigation?: SupplyCase; onExplain: () => void; onReview?: () => void }) {
  const [selectedWeek, setSelectedWeek] = useState<number | null>(null);
  const outlook = item.outlook;
  const future = [...outlook.forecast].sort((a, b) => a.week - b.week);
  const shortage = future.find(week => week.netStock <= 0);
  const nextDelivery = future.find(week => week.plannedReceipts > 0);
  const units = (value: number) => value.toLocaleString('en-GB', { maximumFractionDigits: 0 });
  const date = (value: string) => new Date(value).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' });
  const canChart = complete && future.every(week => Number.isFinite(week.stockLow) && Number.isFinite(week.stockHigh) &&
    Number.isFinite(Date.parse(week.weekEnding)));
  const dates = [outlook.asOf, ...future.map(week => week.weekEnding)];
  const focus = selectedWeek ?? shortage?.week ?? 0;
  const focusStock = focus === 0 ? item.stock.onHand : future[focus - 1]?.netStock;
  const trace = investigation && investigationTraceState(investigation);
  const prediction = trace === 'live' || trace === 'replay' ? investigation?.specialists.find(s => s.name === 'Prediction') : undefined;
  const required = Math.ceil(Math.max(0, ...future.map(w => -w.netStock)));
  const gapStarts = shortage ? Date.parse(shortage.weekEnding) - 7 * 86400000 : 0;
  const supplier = canChart && !stale && required > 0 && (trace === 'live' || trace === 'replay') ? investigation?.candidates.find(c =>
    c.eligible && c.availableUnits >= required && c.quote && c.quote.offeredUnitPrice > c.quote.usualUnitPrice &&
    Date.now() + c.leadDays * 86400000 <= gapStarts) : undefined;
  const quote = supplier?.quote;
  const currency = (value: number, code: string) => value.toLocaleString('en-GB', { style: 'currency', currency: code });

  return <div className="runway-card" aria-label={`Stock runway for ${item.product.name}`}>
    <div className="runway-heading"><div><h2>{item.product.name}</h2><p>{item.product.strength} · {item.product.formulation} · {item.product.code}</p></div></div>
    {stale && <p className="runway-note">Showing the original snapshot, not confirmed current availability.</p>}
    <dl className="outlook-facts">
      <div className={item.stock.onHand > 0 ? 'fact-stock' : 'fact-risk'}><dt>Stock at snapshot</dt><dd>{units(item.stock.onHand)} units</dd><small>{date(outlook.asOf)}</small></div>
      <div className={!canChart || shortage ? 'fact-risk' : 'fact-stock'}><dt>First projected supply gap</dt><dd>{!canChart ? 'Forecast incomplete' : shortage ? date(shortage.weekEnding) : 'None projected'}</dd>
        <small>{canChart && shortage ? `Week ${shortage.week} ending on this date` : canChart ? 'Within the 26-week forecast' : 'Supply risk cannot be ruled out'}</small></div>
      <div className="fact-delivery"><dt>Next planned delivery</dt><dd>{nextDelivery ? `${units(nextDelivery.plannedReceipts)} units` : canChart ? 'None shown' : 'Not confirmed'}</dd>
        {nextDelivery && <small>Week ending {date(nextDelivery.weekEnding)}</small>}</div>
    </dl>
    <h3>Six-month supply forecast</h3>
    <p className="outlook-caption">26 weeks from the snapshot. Shading shows demand stress; deliveries are assumed, not guaranteed. No forecast is available for months 7–12.</p>
    {canChart && <>
      <OutlookChart title={`Projected stock balance for ${item.product.name}, in units, by week ending`} xLabel="Week ending (snapshot at start)" yLabel="Stock balance (units)" values={[item.stock.onHand, ...future.map(week => week.netStock)]}
        lower={[item.stock.onHand, ...future.map(week => week.stockLow)]} upper={[item.stock.onHand, ...future.map(week => week.stockHigh)]}
        stockBalance gap={shortage?.week} focus={focus}
        deliveries={future.filter(week => week.plannedReceipts > week.demand).map(week => week.week)}
        labels={[0, 9, 17, 26].map(index => [index, date(dates[index]).replace(/ \d{4}$/, '')])} />
      <div className="outlook-timeline">
        <div className="outlook-date-control">
          <label htmlFor="forecast-date">Inspect a forecast date</label>
          <input id="forecast-date" type="range" min={0} max={future.length} value={focus} onChange={event => setSelectedWeek(event.target.valueAsNumber)}
            aria-valuetext={`${date(dates[focus])}: ${units(focusStock)} units ${focus === 0 ? 'recorded' : 'projected'}`} />
          {(nextDelivery || shortage) && <div className="outlook-jumps">
            {nextDelivery && <button className="button secondary" type="button" onClick={() => setSelectedWeek(nextDelivery.week)}>Jump to next delivery</button>}
            {shortage && <button className="button secondary" type="button" onClick={() => setSelectedWeek(shortage.week)}>Jump to first gap</button>}
          </div>}
        </div>
        <output htmlFor="forecast-date"><strong>{date(dates[focus])}</strong>
          <span>{focus === 0 ? `${units(focusStock)} units recorded` : focusStock < 0 ? `${units(-focusStock)} units unmet` : `${units(focusStock)} units remaining`}</span>
          {focus > 0 && <small>Expected usage: {units(future[focus - 1].demand)} units · Planned delivery: {units(future[focus - 1].plannedReceipts)} units</small>}
        </output>
      </div>
    </>}
    <section className="outlook-insight">
      <h3>{prediction ? trace === 'live' ? 'Recorded AI summary' : 'Recorded Replay summary' : 'What this forecast means'}</h3>
      <p>{prediction?.summary ?? (!canChart ? 'The forecast is incomplete.' : shortage
        ? `Stock is projected to run out by the week ending ${date(shortage.weekEnding)}, based on planned deliveries.`
        : 'No supply gap is projected in the next 26 weeks, based on planned deliveries.')}</p>
      {supplier && quote && <div className="outlook-approval"><strong>{investigation?.approval?.status === 'approved' ? 'Simulated approval recorded' : 'Manual approval required before ordering'}</strong>
        <p>{supplierDisplayName(supplier.supplier)} could cover the modelled gap with {units(required)} units at a {supplier.leadDays}-day lead time.
          Synthetic quote: {currency(quote.offeredUnitPrice, quote.currency)} per unit vs {currency(quote.usualUnitPrice, quote.currency)} usual
          {' '}({currency((quote.offeredUnitPrice - quote.usualUnitPrice) * required, quote.currency)} extra). No real order is placed.</p>
        {onReview && <button className="button secondary" type="button" onClick={onReview}>Review proposal</button>}
      </div>}
      <button className="button secondary" type="button" onClick={onExplain}><Icon name="spark" />{prediction ? 'See specialist evidence' : 'Investigate this medicine'}</button>
    </section>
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
      {canChart && outlook.history.length > 0 && <OutlookChart title={`Weekly demand history and forecast for ${item.product.name}, in units per week`} xLabel="Time relative to snapshot" yLabel="Demand (units per week)" values={[...outlook.history.map(week => week.demand), ...future.map(week => week.demand)]}
        lower={[...outlook.history.map(week => week.demand), ...future.map(week => week.demandLow)]}
        upper={[...outlook.history.map(week => week.demand), ...future.map(week => week.demandHigh)]} split={outlook.history.length - 1}
        labels={[...(outlook.history.length - 1 >= future.length / 2 ? [[0, 'History'] as [number, string]] : []),
          [outlook.history.length - 1, 'Snapshot'], [outlook.history.length - 1 + future.length, 'Week 26']]} />}
      <p>Method: {outlook.method}. Weekly demand change: {outlook.weeklyTrend.toLocaleString('en-GB')} units/week.</p>
      <p>Rolling-origin backtest: lower weighted absolute percentage error is better. Baseline repeats the last observed weekly demand. Each fit uses only observations before its test origin.</p>
      <table><thead><tr><th>Ahead</th><th>Tests</th><th>Fitted error</th><th>Baseline error</th></tr></thead><tbody>{outlook.backtests.map(test => <tr key={test.horizonWeeks}><td>{test.horizonWeeks} weeks</td><td>{test.origins}</td><td>{test.modelWape}%</td><td>{test.baselineWape}%</td></tr>)}</tbody></table>
      <p>{outlook.limitations} This is a small statistical learning demonstrator, not a validated clinical or production forecasting system. New dataset-bound case assessments use this same receipt-aware projection; historical cases keep their original evidence.</p>
      <div className="table-scroll"><table><caption>Weekly forecast, all quantities in inventory units. A negative balance means unmet demand.</caption><thead><tr><th>Week ending</th><th>Expected usage</th><th>Planned deliveries</th><th>End-of-week balance</th></tr></thead><tbody>{future.map(week => <tr key={week.week}><td>{week.week} · {date(week.weekEnding)}</td><td>{Math.round(week.demand)}</td><td>{week.plannedReceipts}</td><td>{Math.round(week.netStock)}</td></tr>)}</tbody></table></div>
      <h4>Synthetic historical observations</h4><div className="table-scroll"><table><thead><tr><th>Week ending</th><th>Demand</th><th>Receipts</th><th>Supplier lead</th></tr></thead><tbody>{outlook.history.map(week => <tr key={week.weekEnding}><td>{date(week.weekEnding)}</td><td>{week.demand}</td><td>{week.receivedUnits}</td><td>{week.supplierLeadDays}d</td></tr>)}</tbody></table></div>
    </details>
    <p className="runway-note">A new case pins this published outlook and source fingerprint for supplier review. It does not approve an intervention or modify this baseline.</p>
  </div>;
}

function OutlookChart({ title, xLabel, yLabel, values, lower, upper, labels, split, stockBalance, gap, focus, deliveries }: { title: string; xLabel: string; yLabel: string; values: number[]; lower: number[]; upper: number[]; labels: [number, string][]; split?: number; stockBalance?: boolean; gap?: number; focus?: number; deliveries?: number[] }) {
  const min = Math.min(0, ...lower);
  const max = Math.max(1, ...upper);
  const x = (index: number) => 76 + index / (values.length - 1) * 488;
  const y = (value: number) => 18 + (max - value) / (max - min) * 175;
  const points = (numbers: number[]) => numbers.map((value, i) => `${x(i)},${y(value)}`).join(' ');
  const band = `${points(upper)} ${lower.map((value, i) => `${x(i)},${y(value)}`).reverse().join(' ')}`;
  const ticks = min < 0 ? [min, 0, max] : [0, max / 2, max];
  return <div className="outlook-chart">
    <span className="outlook-axis-title" aria-hidden="true">{yLabel}</span>
    <svg className="runway-chart" viewBox="0 0 610 230" role="img" aria-label={stockBalance ? `${title}. Below zero represents unmet demand; shading shows the demand stress range.` : title}>
    <title>{title}</title>
    {ticks.map((tick, i) => <g key={i}><line className="chart-grid" x1={x(0)} x2={x(values.length - 1)} y1={y(tick)} y2={y(tick)} />
      <line className="outlook-axis" x1={x(0) - 5} x2={x(0)} y1={y(tick)} y2={y(tick)} />
      <text className="chart-label" x={x(0) - 9} y={y(tick) + 4} textAnchor="end">{Intl.NumberFormat('en-GB', { notation: 'compact', maximumFractionDigits: 1 }).format(tick)}</text></g>)}
    <polygon className="forecast-band" points={band} />
    <line className={stockBalance ? 'chart-stockout' : 'chart-grid'} x1={x(0)} x2={x(values.length - 1)} y1={y(0)} y2={y(0)} />
    {split !== undefined && <line className="chart-grid" x1={x(split)} x2={x(split)} y1={18} y2={193} />}
    <polyline className="chart-line" points={points(values)} />
    {deliveries?.map(week => <g key={week} className="chart-delivery" transform={`translate(${x(week)},${y(values[week])})`}>
      <circle r={6} /><path d="M-3 0H3 M0 -3V3" />
    </g>)}
    {gap !== undefined && <g className="chart-gap"><line x1={x(gap)} x2={x(gap)} y1={18} y2={193} /><circle cx={x(gap)} cy={y(values[gap])} r={5} /></g>}
    {focus !== undefined && <circle className="chart-focus" cx={x(focus)} cy={y(values[focus])} r={7} />}
    <path className="outlook-axis" d={`M${x(0)} 18V193H${x(values.length - 1)}`} />
    {labels.map(([index, text]) => <g key={index}><line className="outlook-axis" x1={x(index)} x2={x(index)} y1={193} y2={199} />
      <text className="chart-label" x={x(index)} y={221} textAnchor={index === 0 ? 'start' : index === values.length - 1 ? 'end' : 'middle'}>{text}</text></g>)}
    </svg>
    <span className="outlook-axis-title outlook-axis-title--time" aria-hidden="true">{xLabel}</span>
  </div>;
}

export function CaseWorkspace({ item, busy, sourceBlocked, note, setNote, act, datasetReleaseId }: { item: SupplyCase; busy: boolean; sourceBlocked: boolean; note: string; setNote: (value: string) => void; act: (operation: () => Promise<unknown>) => Promise<void>; datasetReleaseId?: string | null }) {
  const [detailTab, setDetailTab] = useState<'findings' | 'trace' | 'drafts'>('findings');
  const isRunning = running(item);
  const age = Date.now() - Date.parse(item.stock.observedAt);
  const invalidEvidenceTime = !Number.isFinite(age) || age < -300000;
  const needsReassessment = item.status === 'awaitingApproval' && item.approval?.status === 'pending' &&
    item.approval.requiresReassessment && !!item.proposal;
  const canInvestigate = !invalidEvidenceTime && (/^(open|failed)$/i.test(item.status) || needsReassessment);
  const canReview = !invalidEvidenceTime && !!item.proposal && item.status === 'awaitingApproval' && item.approval?.status === 'pending' &&
    !item.approval.requiresReassessment && !item.receipt;
  const supplierEvidenceIsHistorical = sourceBlocked || !canReview ||
    (item.scenario === 'fabric-scenario' && !!datasetReleaseId &&
      !item.evidence.some(e => e.source.startsWith(`Generated Fabric dataset ${datasetReleaseId};`)));
  const pendingReview = item.status === 'awaitingApproval' && item.approval?.status === 'pending';
  const expiredReview = item.status === 'expired' && item.approval?.status === 'expired';
  const aiHandled = item.status === 'aiHandled';
  const autoHandling = [...item.activity].reverse().find(activity => activity.kind === 'aiHandled');
  const showReviewReason = pendingReview || expiredReview;
  const reviewSummary = approvalSummary(item, expiredReview);
  return <>
    <section className="panel detail-header">
      <div className="row"><span className="eyebrow">SOURCE-BOUND CASE {item.id.slice(0, 8).toUpperCase()}</span><Badge status={item.status} /></div>
      <h2>{item.title}</h2><p>{item.product.name} · {item.product.strength} · {item.product.formulation} · {item.product.route}</p>
      <div className="stock-strip"><div><small>On hand</small><strong>{item.stock.onHand.toLocaleString('en-GB')} <em>units</em></strong></div><div><small>Daily demand</small><strong>{item.stock.dailyDemand} <em>units</em></strong></div><div><small>Stock cover</small><strong>{item.stock.daysCover.toFixed(1)} <em>days</em></strong></div></div>
      {(/^(open|failed)$/i.test(item.status) || isRunning || needsReassessment) && !item.receipt && <button className="button primary" disabled={busy || !canInvestigate} onClick={() => void act(() => investigate(item))}>{isRunning ? 'Checking supply risk…' : needsReassessment ? 'Reassess using existing evidence' : 'Check shortage risk'}</button>}
      {item.error && <div className="error" role="alert">{item.error}</div>}
      {invalidEvidenceTime && !item.receipt && <p className="callout">This case's stock evidence has an invalid timestamp. Check the source before proceeding.</p>}
    </section>
    <section className="panel approval-panel"><div className="panel-header"><h2>{aiHandled ? 'AI assessment' : 'Review recommendation'}</h2><Badge status={aiHandled ? 'aiHandled' : item.approval?.status ?? 'No proposal'} /></div>
      {aiHandled ? <div className="approval-reason"><strong>AI approved</strong>
          <p>{item.proposal?.summary}</p>
          <p>{autoHandling?.message ?? 'The investigation was completed without a simulated or external action.'}</p>
        </div> : item.proposal ? <><div className={showReviewReason ? 'approval-reason approval-reason-pending' : 'approval-reason'}>
          <strong>{pendingReview ? 'Why approval is required' : expiredReview ? 'Why approval was required' : 'Recommendation summary'}</strong>
          {showReviewReason && reviewSummary.trigger && <strong className="approval-reason-trigger">{reviewSummary.trigger}</strong>}
          <p>{showReviewReason ? reviewSummary.reason : item.proposal.summary}</p>
          {showReviewReason && reviewSummary.context.length > 0 && <p>{reviewSummary.context.join(' ')}</p>}
          {expiredReview && <p>This recommendation has expired. Refresh the case evidence and reassess before making a decision.</p>}
          {item.approval?.requiresReassessment && <p>This case was reopened. Reassess using the existing evidence before recording a decision.</p>}
        </div>{pendingReview && <div className="proposal-meta"><span>No approval deadline</span></div>}
        {showReviewReason && reviewSummary.detail && <details className="proposal-summary"><summary>View full proposal summary</summary><p>{reviewSummary.detail}</p></details>}
        {showReviewReason && <a className="review-details-link" href="#case-details" onClick={() => setDetailTab('findings')}>See supplier comparison and case details</a>}
        <label htmlFor="review-note">Decision note</label><textarea id="review-note" value={note} onChange={event => setNote(event.target.value)} placeholder="Add a short note before recording your decision." maxLength={500} disabled={busy || !canReview} />
        <div className="action-row"><button className="button primary" disabled={busy || !canReview || !note.trim()} onClick={() => void act(() => decide(item, 'approve', note))}>Approve recommendation</button><button className="button secondary danger-text" disabled={busy || !canReview || !note.trim()} onClick={() => void act(() => decide(item, 'reject', note))}>Do not approve</button></div>
        {expiredReview && <button className="button secondary" disabled={busy} onClick={() => void act(() => reopenReview(item))}>Return to human review</button>}
        {item.approval?.by && item.approval.at && <p className="muted">Decision by {item.approval.by} · {fmt(item.approval.at)} · {item.approval.note}</p>}
      </> : <p className="muted">{item.status === 'escalated' ? 'No eligible supplier was found. Human review is required.' : 'Run an investigation first. A reviewer cannot approve a missing proposal.'}</p>}
      {item.receipt && <div className="receipt"><strong>✓ Simulated execution receipt</strong><code>{item.receipt.id}</code><span>{fmt(item.receipt.at)} · No real stock movement or external communication.</span></div>}
      <details><summary>Refresh case evidence</summary><p>This loads the configured source's current facts and removes the previous recommendation so it can be reviewed again. The dataset itself is not changed.</p><button className="button secondary" disabled={busy || isRunning || !!item.receipt || item.status === 'superseded'} onClick={() => void act(() => invalidate(item, datasetReleaseId))}>Refresh from current dataset</button></details>
    </section>
    <section id="case-details" className="panel">
      <div className="detail-tabs" role="group" aria-label="Case detail view">{(['findings', 'trace', 'drafts'] as const).map(id => <button key={id} aria-pressed={detailTab === id} className={detailTab === id ? 'active' : ''} onClick={() => setDetailTab(id)}>{id === 'findings' ? 'Recommendation details' : id === 'trace' ? 'Investigation trace' : 'Message drafts'}</button>)}</div>
      {detailTab === 'findings' && <div className="findings">
        <div className="findings-metrics">
          <div data-severity={item.forecast?.risk?.trim().toLowerCase()}><span>Shortage outlook</span><strong>{item.forecast?.risk ?? 'Not assessed'}</strong><small>{item.forecast ? item.forecast.daysUntilStockout === null ? 'No shortfall in the published horizon' : `Projected shortfall: ${item.forecast.daysUntilStockout.toFixed(0)} days. ${item.forecast.method}` : 'Run an assessment for a recommendation'}</small></div>
          <div data-severity={item.criticality?.level?.trim().toLowerCase()}><span>Priority</span><strong>{item.criticality?.level ?? 'Not assessed'}</strong><small>Operational prioritisation only; not a clinical decision.</small></div>
        </div>
        {item.criticality && <ul className="factors">{item.criticality.factors.map(factor => <li key={factor}>{factor}</li>)}</ul>}
        <h3>Supplier evaluation</h3>
        <SupplierScorecard key={`${item.id}:${item.version}`} item={item} historical={supplierEvidenceIsHistorical} />
        <h3>Suggested regional distribution</h3>{item.allocation.length === 0
          ? <p className="muted">No distribution has been suggested yet.</p>
          : item.allocation.every(row => row.demand === 0)
            ? <p className="muted">No projected regional shortfall in the published forecast.</p>
            : <div className="allocations">{item.allocation.map(row => <div key={row.region}><div className="row"><strong>{row.region}</strong><span>{row.allocated} / {row.demand} units of projected shortfall</span></div><div className="bar"><span style={{ width: `${row.demand > 0 ? Math.min(100, row.allocated / row.demand * 100) : 0}%` }} /></div></div>)}</div>}
        <h3>Captured evidence</h3><EvidenceList item={item} />
      </div>}
      {detailTab === 'trace' && <InvestigationTrace item={item} />}
      {detailTab === 'drafts' && (item.communication ? <div className="draft-grid"><DraftCard key={`${item.id}:${item.version}:en`} language="English" text={item.communication.english} /><DraftCard key={`${item.id}:${item.version}:nb`} language="Norsk" text={item.communication.norwegian} lang="nb" /><div className="callout">Not sent. Requires clinical and communications review. Professional translation has not been validated.</div></div> : <p className="empty">No communication generated. Nothing has been sent.</p>)}
    </section>
  </>;
}

function DraftCard({ language, text, lang }: { language: string; text: string; lang?: string }) {
  const [copyState, setCopyState] = useState<'idle' | 'copied' | 'unavailable' | 'blocked'>('idle');

  useEffect(() => {
    if (copyState !== 'copied') return;
    const timer = window.setTimeout(() => setCopyState('idle'), 3000);
    return () => window.clearTimeout(timer);
  }, [copyState]);

  async function copy() {
    setCopyState('idle');
    try {
      if (!navigator.clipboard?.writeText) {
        setCopyState('unavailable');
        return;
      }
      await navigator.clipboard.writeText(text);
      setCopyState('copied');
    } catch {
      setCopyState('blocked');
    }
  }

  return <article>
    <div className="row draft-heading"><h3>{language}</h3><div className="draft-actions"><Badge status="Draft" /><button type="button" className="button secondary" aria-label={`Copy ${language} draft to clipboard`} disabled={!text.trim()} onClick={() => void copy()}><Icon name={copyState === 'copied' ? 'check' : 'copy'} />{copyState === 'copied' ? 'Copied' : 'Copy'}</button></div></div>
    <span className="sr-only" role="status">{copyState === 'copied' ? `${language} draft copied to clipboard.` : ''}</span>
    {(copyState === 'unavailable' || copyState === 'blocked') && <small className="draft-copy-error" role="alert">{copyState === 'unavailable' ? 'Clipboard access is unavailable.' : 'The browser blocked clipboard access.'} Select the draft text and copy it manually.</small>}
    <p lang={lang}>{text}</p>
  </article>;
}

function Badge({ status }: { status: string }) { return <span className={`pill ${statusTone(status)}`}>{readable(status)}</span>; }
function EvidenceList({ item }: { item: SupplyCase }) { return <div className="evidence-list">{item.evidence.length === 0 ? <p className="muted">No supporting information captured.</p> : item.evidence.map(row => <div key={row.id}><span className="document-icon"><Icon name="document" /></span><div><strong>{row.label}</strong><small>{row.source} · captured {fmt(row.at)}</small></div></div>)}</div>; }
function message(reason: unknown): string { return reason instanceof Error ? reason.message : 'Unexpected failure. Refresh before retrying; no action is confirmed.'; }
