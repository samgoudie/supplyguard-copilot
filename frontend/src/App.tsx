import { useCallback, useEffect, useId, useRef, useState } from 'react';
import type { MouseEvent } from 'react';
import { createCase, decide, execute, getWorkspace, investigate, invalidate } from './api';
import type { SupplyCase, Workspace } from './contracts';
import SupplyChat from './SupplyChat';
import SupplySummary from './SupplySummary';
import DataProvenance from './DataProvenance';
import { buildOperationalSummary, SHORTAGE_WARNING_WEEKS } from './operational-summary';
import { readWorkspaceLocation, shouldHandleNavigation, workspacePageHref, workspacePages } from './workspace-navigation';
import type { WorkspacePage } from './workspace-navigation';
import fjordPhoto from './assets/norway-fjord.jpg';

const fmt = (date: string) => new Date(date).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' });
const readable = (value: string) => value.replace(/([a-z])([A-Z])/g, '$1 $2').replace(/[-_]/g, ' ');
const running = (item: SupplyCase) => /investigat|running|queued/i.test(item.status);
const statusTone = (status: string) => /fail|reject|error|invalid|block|critical|high|stockout/i.test(status) ? 'danger'
  : /pending|review|awaiting|escalat|warning|stale|moderate|medium/i.test(status) ? 'warning'
    : /complet|approved|resolved|passed|ready|simulat|low/i.test(status) ? 'success' : 'neutral';

export default function App() {
  const [route, setRoute] = useState(() => readWorkspaceLocation(new URL(window.location.href)));
  const [workspace, setWorkspace] = useState<Workspace | null>(null);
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
  const pageContent = useRef<HTMLDivElement>(null);
  const mounted = useRef(true);
  const pageTitle = workspacePages.find(page => page.id === route.page)?.label ?? 'Page not found';
  const pollEvery = workspace?.dataSource?.provider === 'Fabric' && !workspace.cases.some(running) ? 30000 : 5000;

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
    document.title = `${pageTitle} | Supply guard`;
    window.scrollTo(0, 0);
    pageContent.current?.querySelector('h1')?.focus({ preventScroll: true });
  }, [pageTitle]);

  const refresh = useCallback(async () => {
    try {
      const next = await getWorkspace();
      if (!mounted.current) return;
      setWorkspace(next);
      setScenario(current => next.scenarios.some(item => item.id === current) ? current : next.scenarios[0]?.id ?? '');
      setNewMedicine(current => next.medicines.some(item => item.id === current) ? current : next.medicines[0]?.id ?? '');
      setLastRefresh(new Date());
      setRefreshError(null);
    } catch (reason: unknown) {
      if (mounted.current) setRefreshError(message(reason));
      throw reason;
    }
  }, []);
  useEffect(() => {
    mounted.current = true;
    // refresh reports failures; polling must also consume the rejected promise.
    const poll = () => { void refresh().catch(() => undefined); };
    poll();
    const timer = setInterval(poll, pollEvery);
    return () => { mounted.current = false; clearInterval(timer); };
  }, [refresh, pollEvery]);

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
  const supplySummary = workspace ? buildOperationalSummary(workspace) : null;
  const highRisk = supplySummary?.shortageRisks.length ?? 0;
  const pending = supplySummary?.pendingCases.length ?? 0;
  const completed = cases.filter(item => item.receipt).length;
  const medicineId = route.page === 'cases' && current ? current.product.code : selectedMedicine ?? current?.product.code ?? medicines[0]?.id ?? null;
  const missingMedicine = !!workspace && !!selectedMedicine && !medicines.some(item => item.id === selectedMedicine);

  function navigate(page: WorkspacePage, nextMedicine: string | null = medicineId, nextCase: string | null = selected) {
    const href = workspacePageHref(page, nextMedicine, nextCase);
    if (href !== window.location.pathname + window.location.search + window.location.hash) {
      window.history.pushState(null, '', href);
    }
    setRoute(readWorkspaceLocation(new URL(window.location.href)));
    setSelectedMedicine(nextMedicine);
    setSelected(nextCase);
    if (nextCase !== selected) setNote('');
  }

  function followPage(event: MouseEvent<HTMLAnchorElement>, page: WorkspacePage) {
    if (!shouldHandleNavigation(event)) return;
    event.preventDefault();
    navigate(page);
  }

  function openSummaryDetail(medicineId: string, caseId?: string) {
    navigate(caseId ? 'cases' : 'outlook', medicineId, caseId ?? null);
  }

  return <div className="app">
    <aside className="sidebar">
      <a className="brand" href={workspacePageHref('overview', medicineId, selected)} onClick={event => followPage(event, 'overview')} aria-label="Supply guard home, powered by copilot"><GuardMark /><span>Supply guard<small>powered by copilot</small></span></a>
      <div className="workspace-label">YOUR WORKSPACE</div>
      <nav aria-label="Main navigation">
        {workspacePages.map((page, index) => <a key={page.id} className={`nav${route.page === page.id ? ' active' : ''}`}
          href={workspacePageHref(page.id, medicineId, selected)} onClick={event => followPage(event, page.id)}
          aria-current={route.page === page.id ? 'page' : undefined}><span className="nav-index">{String(index + 1).padStart(2, '0')}</span>{page.label}</a>)}
      </nav>
      <div className="sidebar-motif" aria-hidden="true"><svg viewBox="0 0 100 180"><path d="M50 5C5 30 5 60 50 90s45 60 0 85M50 5c45 25 45 55 0 85s-45 60 0 85M50 5v170" /><path d="M50 35C25 50 25 65 50 80s25 30 0 45-25 30 0 45" /></svg></div>
      <div className="sidebar-bottom">
        <span className="status-dot" />Supply operations
        <span className="sidebar-caption">Inspired by Norway.<br />Decisions led by people.</span>
      </div>
    </aside>
    <main>
      <header className="topbar"><span className="breadcrumb">Medicine supply <span>/</span> <strong>{pageTitle}</strong></span><AccountIdentity workspace={workspace} />{!workspace && <a className="button primary" href="/auth/login">Sign in with Microsoft</a>}</header>
      <div className="page" ref={pageContent}>
        {route.page === 'overview' ? <>
        <SupplySummary summary={supplySummary} refreshError={refreshError} operationError={error} onNavigate={openSummaryDetail} />
        <section className="page-heading heritage-hero executive-hero" aria-labelledby="overview-title">
          <div className="hero-photo"><img src={fjordPhoto} alt="" width={740} height={740} decoding="async" fetchPriority="high" /></div>
          <div className="hero-copy"><div className="eyebrow">MEDICINE SUPPLY OPERATIONS</div><h2 id="overview-title">Medicine availability.<em>A clearer horizon.</em></h2><p>Anticipate shortages. Explore the evidence.<br />Keep every decision in human hands.</p><div className="hero-details"><span>26-week generated outlook</span><span>Human review required</span></div><button className="button hero-refresh" onClick={() => void act(refresh)} disabled={busy}>↻ Refresh overview</button></div>
          <span className="hero-coordinate" aria-hidden="true">NORWEGIAN HERITAGE / A NEW PERSPECTIVE</span>
        </section>
        </> : <section className="workspace-page-heading">
          <div><span className="eyebrow">YOUR WORKSPACE</span><h1 tabIndex={-1}>{pageTitle}</h1><p>{route.page === 'outlook'
            ? 'Explore stock, demand and delivery forecasts for each medicine.'
            : route.page === 'cases' ? 'Investigate unresolved cases, inspect evidence and review recommendations.'
              : 'This workspace page does not exist. Choose a page from the navigation.'}</p></div>
          {route.page !== 'not-found' && <button className="button secondary" disabled={busy} onClick={() => void act(refresh)}>Refresh workspace</button>}
        </section>}
        {workspace && <DataProvenance source={workspace.dataSource} lastKnown={!!refreshError} />}
        {refreshError && route.page !== 'overview' && <div className="error" role="alert"><strong>Workspace refresh failed.</strong> {refreshError} Any figures shown are from the last successful load.</div>}
        {error && <div className="error" role="alert"><strong>Operation not confirmed.</strong> {error}<button onClick={() => setError(null)} aria-label="Dismiss error">×</button></div>}
        {!workspace && route.page !== 'overview' && route.page !== 'not-found' && !refreshError && !error && <div className="loading"><div className="spinner" />Connecting to the authenticated workspace…</div>}
        {workspace && route.page === 'outlook' && <>
          <div className="stats stats--two"><Stat label="Medicines tracked" value={medicines.length} note={workspace.dataSource?.provider === 'Fabric' ? 'Three years of generated history' : 'Six months of generated history'} /><Stat label="Shortfall within 8 weeks" value={highRisk} note="Fitted demand + planned deliveries" /></div>
          {missingMedicine ? <div className="error" role="alert"><strong>Medicine not found.</strong> The requested medicine is not in this workspace. {medicines[0] && <button className="button secondary" onClick={() => navigate('outlook', medicines[0].id, null)}>Show available medicines</button>}</div>
          : <AvailabilityOverview medicines={medicines} cases={cases} selected={medicineId} busy={busy || !!refreshError} horizon={horizon} onHorizon={setHorizon}
            onSelect={id => navigate('outlook', id, cases.find(item => item.product.code === id)?.id ?? null)}
            onAssess={id => { const existing = cases.find(item => item.product.code === id); if (existing) { navigate('cases', id, existing.id); return; } void act(async () => { const item = await createCase(scenario, id, workspace.dataSource?.releaseId); navigate('cases', id, item.id); }); }} />}
        </>}
        {workspace && route.page === 'cases' && <>
          <div className="stats stats--three"><Stat label="Cases needing attention" value={supplySummary?.attentionCases.length ?? 0} note="Unresolved cases, each counted once" /><Stat label="Ready for approval" value={pending} note="Unexpired proposals awaiting a decision" /><Stat label="Completed simulations" value={completed} note="No real-world actions taken" /></div>
          {selected && !current && !busy && <div className="error" role="alert"><strong>Case not found.</strong> The requested case is not in this workspace. Choose another case below.</div>}
          <div className="operations-grid" id="case-review">
              <section className="panel case-panel"><div className="panel-header"><h2>Shortage cases</h2><span className="count">{cases.length}</span></div>
                <details className="scenario-controls"><summary>Add a case</summary><div className="new-case"><label htmlFor="medicine">Choose medicine</label><select id="medicine" value={newMedicine} onChange={event => setNewMedicine(event.target.value)} disabled={busy}>{medicines.map(item => <option key={item.id} value={item.id}>{item.product.name} · {item.product.strength}</option>)}</select><label htmlFor="scenario">Case source</label><select id="scenario" value={scenario} onChange={event => setScenario(event.target.value)} disabled={busy}>{workspace.scenarios.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}</select><p>{workspace.scenarios.find(item => item.id === scenario)?.description}</p><button className="button primary" disabled={busy || !!refreshError || !scenario || !newMedicine} onClick={() => void act(async () => { const item = await createCase(scenario, newMedicine, workspace.dataSource?.releaseId); navigate('cases', newMedicine, item.id); })}>+ Add case</button></div></details>
                <div className="case-list">{cases.length === 0 && <div className="empty">No cases have been assessed. Add a case or choose a medicine on the Supply outlook page.</div>}{cases.map(item => <button key={item.id} className={selected === item.id ? 'case-card selected' : 'case-card'} onClick={() => navigate('cases', item.product.code, item.id)}><div className="row"><span className="case-code">{item.product.code}</span><Badge status={item.status} /></div><strong>{item.product.name}</strong><span>{item.product.strength} · {item.product.formulation}</span><div className="row case-meta"><span>{item.stock.daysCover.toFixed(1)} days cover</span><span>v{item.version}</span></div></button>)}</div>
              </section>
              <div className="case-workspace">{current ? <CaseWorkspace item={current} busy={busy} note={note} setNote={setNote} act={act} datasetReleaseId={workspace.dataSource?.releaseId} /> : <section className="panel welcome"><div className="welcome-icon">◈</div><h2>Review a medicine case</h2><p>Select a case to see its stock position, shortage outlook, suggested alternatives and draft messages.</p><div className="journey">Check stock → Review options → Decide</div><p className="muted">Recommendations use generated stock data. No orders or messages are sent.</p></section>}</div>
          </div>
        </>}
        {workspace && <SupplyChat medicines={medicines} selectedMedicineId={medicineId} />}
        <footer><span>Supply guard · powered by copilot · Staff review required</span><span>{lastRefresh ? `Workspace loaded ${lastRefresh.toLocaleTimeString('en-GB')}` : 'Not synchronised'}</span></footer>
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
    <div className={`identity-status ${mode}`} data-authentication={mode}><span className="identity-badge"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="m12 3 8 3v6c0 4-3 7-8 10-5-3-8-6-8-10V6Z" /><path d={mode === 'entra' ? 'm8 12 3 3 5-6' : 'M12 8v5m0 3v1'} /></svg>{label}</span><small>{detail}</small></div>
  </section>;
}

function AvailabilityOverview({ medicines, cases, selected, busy, horizon, onHorizon, onSelect, onAssess }: { medicines: Workspace['medicines']; cases: SupplyCase[]; selected: string | null; busy: boolean; horizon: number; onHorizon: (value: number) => void; onSelect: (id: string) => void; onAssess: (id: string) => void }) {
  const current = medicines.find(item => item.id === selected) ?? medicines[0];

  return <section className="panel availability-panel" aria-labelledby="availability-title">
    <div className="availability-heading">
      <div><span className="eyebrow">02 / LONG-RANGE EARLY WARNING</span><h2 id="availability-title">Stock and shortage outlook</h2><p>See what is available today, how quickly it is being used and when future deliveries may no longer meet demand.</p></div>
      <span className="pill neutral">Synthetic case data</span>
    </div>
    {medicines.length === 0 ? <div className="empty">No synthetic medicine snapshots are available.</div> : <>
      <PortfolioChart medicines={medicines} selected={current?.id ?? null} horizon={horizon} onHorizon={onHorizon} onSelect={onSelect} />
      <div className="availability-content">
      <div className="availability-list" role="group" aria-label="Medicine stock snapshots">
        <div className="availability-guide"><strong>Today vs the weeks ahead</strong><p>Stock lasts assumes no more deliveries. Forecast shortage includes planned deliveries and changing demand, so it can be much later.</p></div>
        <div className="availability-columns" aria-hidden="true"><span>Medicine</span><span>Available now</span><span>Stock lasts</span><span>Forecast shortage</span></div>
        {medicines.map(item => {
          const coverDays = item.stock.dailyDemand > 0 ? item.stock.onHand / item.stock.dailyDemand : Number.POSITIVE_INFINITY;
          const shortage = item.outlook.forecast.find(week => week.netStock <= 0);
          const risk = shortage && shortage.week <= SHORTAGE_WARNING_WEEKS ? 'high' : shortage ? 'moderate' : 'low';
          const isSelected = item.id === current?.id;
          return <button key={item.id} type="button" aria-pressed={isSelected} className={`availability-row${isSelected ? ' selected' : ''}`} onClick={() => onSelect(item.id)}>
            <span className="medicine-name"><span className="medicine-icon" aria-hidden="true">Rx</span><span><strong>{item.product.name}</strong><small>{item.product.code} · {item.product.strength}</small></span></span>
            <span className="availability-amount" data-label="Available now"><strong>{item.stock.onHand.toLocaleString('en-GB')} units</strong><small>{item.stock.dailyDemand.toLocaleString('en-GB')} units used each day</small></span>
            <span className="availability-cover" data-label="Stock lasts"><strong>{Number.isFinite(coverDays) ? `${coverDays.toFixed(1)} days` : 'No current usage'}</strong><small>without deliveries</small></span>
            <span className="availability-risk" data-label="Forecast shortage"><Badge status={risk} /><small>{shortage ? `In ${shortage.week} weeks` : 'None in 26 weeks'}</small></span>
          </button>;
        })}
        <div className="availability-footnote"><strong>Warning key:</strong> High = forecast shortage within 8 weeks; Moderate = within 9–26 weeks; Low = none within 26 weeks. These are timing categories, not clinical severity or probabilities. Select a medicine for the calculation and charts. All figures are synthetic inventory units, not milligrams, patient counts or prescribing doses.</div>
      </div>
      {current && <StockRunway item={current} horizon={horizon} onHorizon={onHorizon} busy={busy} assessed={cases.some(item => item.product.code === current.id)} onAssess={onAssess} />}
    </div></>}
  </section>;
}

const medicineColours = ['#245e7c', '#a55528', '#785498', '#b13f55', '#31746f', '#70651e'];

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
  const risk = portfolioShortage && portfolioShortage.week <= SHORTAGE_WARNING_WEEKS ? 'high' : portfolioShortage ? 'moderate' : 'low';
  const coverDays = item.stock.dailyDemand > 0 ? item.stock.onHand / item.stock.dailyDemand : null;
  const nextDelivery = future.find(week => week.plannedReceipts > 0);
  const units = (value: number) => value.toLocaleString('en-GB', { maximumFractionDigits: 0 });
  const date = (value: string) => new Date(value).toLocaleDateString('en-GB', { day: 'numeric', month: 'short' });
  const snapshotDays = coverDays !== null ? Math.ceil(coverDays) + 1 : 7;
  const snapshotStock = Array.from({ length: snapshotDays + 1 }, (_, day) => Math.max(0, item.stock.onHand - item.stock.dailyDemand * day));

  return <div className="runway-card" aria-label={`Stock runway for ${item.product.name}`}>
    <div className="runway-heading"><div><span className="eyebrow">SELECTED MEDICINE</span><h3>{item.product.name}</h3><p>{item.product.code} · {item.product.formulation}</p></div><Badge status={risk} /></div>
    <dl className="stock-explainer">
      <div><dt>Available today</dt><dd>{units(item.stock.onHand)} <small>units in stock</small></dd></div>
      <div><dt>Current daily usage</dt><dd>{units(item.stock.dailyDemand)} <small>units used each day</small></dd></div>
      <div><dt>Stock lasts without deliveries</dt><dd>{coverDays !== null ? coverDays.toFixed(1) : 'No current usage'} <small>{coverDays !== null ? 'days at current usage' : 'no depletion at this rate'}</small></dd></div>
      <div><dt>Next planned delivery</dt><dd>{nextDelivery ? units(nextDelivery.plannedReceipts) : 'None'} <small>{nextDelivery ? `units in week ending ${date(nextDelivery.weekEnding)}` : 'in the selected period'}</small></dd></div>
    </dl>
    <p className="stock-calculation">{coverDays !== null ? `${units(item.stock.onHand)} units in stock ÷ ${units(item.stock.dailyDemand)} units used each day = ${coverDays.toFixed(1)} days of supply if no deliveries arrive.` : 'With no current daily usage, this stock does not deplete at the snapshot rate.'} This is today's snapshot, not the longer-range forecast below.</p>
    <h4>How long today's stock lasts: {item.product.name}</h4>
    <div className="snapshot-chart"><OutlookChart title={`Daily stock remaining for ${item.product.name}, with no further deliveries`} values={snapshotStock} lower={snapshotStock} upper={snapshotStock} labels={[[0, 'Today'], [snapshotDays, `Day ${snapshotDays}`]]} /></div>
    <p className="runway-note">{coverDays !== null ? `Today's stock reaches zero after about ${coverDays.toFixed(1)} days at the current usage rate. ` : 'Stock remains unchanged at the current zero-usage rate. '}This small chart excludes all future deliveries. The weekly forecast below cannot rule out shortages between deliveries.</p>
    <label className="forecast-horizon">Forecast horizon<select value={horizon} onChange={event => onHorizon(Number(event.target.value))}><option value={13}>3 months (13 weeks)</option><option value={26}>6 months (26 weeks)</option></select></label>
    <div className="runway-callout"><strong>{shortage ? `Expected shortage in ${shortage.week} weeks · week ending ${date(shortage.weekEnding)}` : `No forecast shortage within ${horizon} weeks`}</strong><span>{shortage ? `By that week's end, forecast demand exceeds available stock and planned deliveries by about ${units(Math.ceil(-shortage.netStock))} units. ` : 'Planned deliveries are sufficient to meet the central demand forecast at each week end. '}{stressed ? `If demand is higher, the first shortfall could be in week ${stressed.week}. ` : ''}This is a synthetic scenario, not a guaranteed outcome; shortages within a week remain possible.</span></div>
    <h4>Will stock and deliveries meet demand?</h4>
    <p className="runway-note">Each week: previous balance + planned deliveries − forecast usage. Above zero: units remaining. At zero: no spare stock. Below zero: units needed but not supplied.</p>
    <OutlookChart title={`Projected net stock for ${item.product.name}`} values={[item.stock.onHand, ...future.map(week => week.netStock)]}
      lower={[item.stock.onHand, ...future.map(week => week.stockLow)]} upper={[item.stock.onHand, ...future.map(week => week.stockHigh)]}
      warningWindow labels={[[0, 'Now'], [6, '6 weeks'], [8, '8 weeks'], [horizon, `${horizon} weeks`]]} />
    <p className="runway-note">Highlighted: 6–8-week warning window. Below zero = cumulative unmet units, not physical negative stock. Stock shading is a stress envelope, not a probability.</p>
    <details className="forecast-evidence"><summary>Forecast evidence, deliveries and limitations</summary>
      <h4>Units needed each week: history and forecast</h4>
      <p>Left of Now: {outlook.history.length} weeks of recorded generated usage. Right of Now: estimated future usage. A rising line means more units are expected to be needed each week.</p>
      <OutlookChart title={`Weekly demand history and forecast for ${item.product.name}`} values={[...outlook.history.map(week => week.demand), ...future.map(week => week.demand)]}
        lower={[...outlook.history.map(week => week.demand), ...future.map(week => week.demandLow)]}
        upper={[...outlook.history.map(week => week.demand), ...future.map(week => week.demandHigh)]} split={outlook.history.length - 1}
        labels={[[0, `${outlook.history.length - 1} weeks ago`], [outlook.history.length - 1, 'Now'], [outlook.history.length - 1 + horizon, `In ${horizon} weeks`]]} />
      <div className="chart-legend"><span><i className="legend-stock" />History / fitted forecast</span><span>Shading: demand range estimate</span></div>
      <p>Method: {outlook.method}. Weekly demand change: {outlook.weeklyTrend.toLocaleString('en-GB')} units/week. History window: {date(outlook.history[0].weekEnding)} to {date(outlook.asOf)}.</p>
      <p>Rolling-origin backtest: lower weighted absolute percentage error is better. Baseline repeats the last observed weekly demand. Each prediction uses only observations before its test origin.</p>
      <table><thead><tr><th>Ahead</th><th>Tests</th><th>Model error</th><th>Baseline error</th></tr></thead><tbody>{outlook.backtests.map(test => <tr key={test.horizonWeeks}><td>{test.horizonWeeks} weeks</td><td>{test.origins}</td><td>{test.modelWape}%</td><td>{test.baselineWape}%</td></tr>)}</tbody></table>
      <p>{outlook.limitations} This forecast uses a small statistical model and has not been validated for clinical or production use. The existing case assessment still uses its separate snapshot rules.</p>
      <div className="table-scroll"><table><caption>Weekly forecast, all quantities in inventory units. A negative balance means unmet demand.</caption><thead><tr><th>Week ending</th><th>Expected usage</th><th>Planned deliveries</th><th>End-of-week balance</th></tr></thead><tbody>{future.map(week => <tr key={week.week}><td>{week.week} · {date(week.weekEnding)}</td><td>{Math.round(week.demand)}</td><td>{week.plannedReceipts}</td><td>{Math.round(week.netStock)}</td></tr>)}</tbody></table></div>
      <h4>Synthetic historical observations</h4><div className="table-scroll"><table><thead><tr><th>Week ending</th><th>Demand</th><th>Receipts</th><th>Supplier lead</th></tr></thead><tbody>{outlook.history.map(week => <tr key={week.weekEnding}><td>{date(week.weekEnding)}</td><td>{week.demand}</td><td>{week.receivedUnits}</td><td>{week.supplierLeadDays}d</td></tr>)}</tbody></table></div>
    </details>
    <p className="runway-note">The case button below opens a separate current-stock supplier assessment; it does not run or approve this long-range forecast.</p>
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
  const proposalCurrent = !!item.proposal && Date.parse(item.proposal.expiresAt) > Date.now();
  const canInvestigate = /^(open|failed)$/i.test(item.status);
  const canReview = proposalCurrent && item.status === 'awaitingApproval' && item.approval?.status === 'pending' && !item.receipt;
  return <>
    <section className="panel detail-header">
      <div className="row"><span className="eyebrow">CURRENT-STOCK CASE {item.id.slice(0, 8).toUpperCase()}</span><Badge status={item.status} /></div>
      <h2>{item.title}</h2><p>{item.product.name} · {item.product.strength} · {item.product.formulation} · {item.product.route}</p>
      <div className="stock-strip"><div><small>On hand</small><strong>{item.stock.onHand.toLocaleString('en-GB')} <em>units</em></strong></div><div><small>Daily demand</small><strong>{item.stock.dailyDemand} <em>units</em></strong></div><div><small>Stock cover</small><strong>{item.stock.daysCover.toFixed(1)} <em>days</em></strong></div></div>
      <div className="row"><span className="muted">Stock information updated {fmt(item.stock.observedAt)}</span><button className="button primary" disabled={busy || !canInvestigate || !!item.receipt} onClick={() => void act(() => investigate(item))}>{isRunning ? 'Checking supply risk…' : 'Check shortage risk'}</button></div>
      {item.error && <div className="error" role="alert">{item.error}</div>}
    </section>
    <section className="panel">
      <div className="detail-tabs">{(['findings', 'drafts'] as const).map(id => <button key={id} className={detailTab === id ? 'active' : ''} onClick={() => setDetailTab(id)}>{id === 'findings' ? 'Recommendation details' : 'Message drafts'}</button>)}</div>
      {detailTab === 'findings' && <div className="findings">
        <div className="findings-metrics"><div><span>Shortage outlook</span><strong>{item.forecast?.risk ?? 'Not assessed'}</strong><small>{item.forecast ? `About ${item.forecast.daysUntilStockout.toFixed(0)} days of stock at current demand` : 'Run an assessment for a recommendation'}</small></div><div><span>Priority</span><strong>{item.criticality?.level ?? 'Not assessed'}</strong><small>Operational prioritisation only; not a clinical decision.</small></div></div>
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
        {!proposalCurrent && !item.receipt && <div className="callout" role="alert">The proposal has expired or its deadline cannot be confirmed. Obtain a current assessment before recording a decision or simulated action.</div>}
        <div className="action-row"><button className="button primary" disabled={busy || !canReview || !note.trim()} onClick={() => void act(() => decide(item, 'approve', note))}>Approve recommendation</button><button className="button secondary danger-text" disabled={busy || !canReview || !note.trim()} onClick={() => void act(() => decide(item, 'reject', note))}>Do not approve</button><button className="button secondary" disabled={busy || !approved || !proposalCurrent || !!item.receipt || isRunning} onClick={() => void act(() => execute(item))}>Record simulated action</button></div>
        {item.approval?.by && item.approval.at && <p className="muted">Decision by {item.approval.by} · {fmt(item.approval.at)} · {item.approval.note}</p>}
      </> : <p className="muted">Run an investigation first. A reviewer cannot approve a missing proposal.</p>}
      {item.receipt && <div className="receipt"><strong>✓ Simulated execution receipt</strong><code>{item.receipt.id}</code><span>{fmt(item.receipt.at)} · No real stock movement or external communication.</span></div>}
      <details><summary>Refresh case evidence</summary><p>This loads the configured source's current facts and removes the previous recommendation so it can be reviewed again. The dataset itself is not changed.</p><button className="button secondary" disabled={busy || isRunning || !!item.receipt} onClick={() => void act(() => invalidate(item, datasetReleaseId))}>Refresh from current dataset</button></details>
    </section>
  </>;
}

function Badge({ status }: { status: string }) { return <span className={`pill ${statusTone(status)}`}>{readable(status)}</span>; }
function Stat({ label, value, note }: { label: string; value: number; note: string }) { return <article className="stat"><span>{label}</span><strong>{value}</strong><small>{note}</small></article>; }
function EvidenceList({ item }: { item: SupplyCase }) { return <div className="evidence-list">{item.evidence.length === 0 ? <p className="muted">No supporting information captured.</p> : item.evidence.map(row => <div key={row.id}><span className="document-icon">▤</span><div><strong>{row.label}</strong><small>{row.source} · captured {fmt(row.at)}</small></div></div>)}</div>; }
function message(reason: unknown): string { return reason instanceof Error ? reason.message : 'Unexpected failure. Refresh before retrying; no action is confirmed.'; }
