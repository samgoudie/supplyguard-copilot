import { useEffect, useRef, useState } from 'react';
import type { MouseEvent, PointerEvent } from 'react';
import { cancelScenarioRun, getScenarioConfiguration, getScenarioResult, getScenarioRuns, startScenarioRun } from './api';
import type { ScenarioConfiguration, ScenarioParameters, ScenarioResult, ScenarioRun, SupplyCase, Workspace } from './contracts';
import { scenarioShortfallBand } from './scenario-shortfall';
import { scenarioRunHref, scenarioRunId, shouldHandleNavigation } from './workspace-navigation';
import './scenario-planning.css';

const terminal = (status: string) => ['completed', 'failed', 'cancelled', 'cleanupRequired'].includes(status);
const readable = (status: string) => status.replace(/([a-z])([A-Z])/g, '$1 $2');
const date = (value: string) => new Date(value).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' });
const describe = (error: unknown) => error instanceof Error ? error.message : 'Scenario operation could not be confirmed.';

export default function ScenarioPlanningPage({ workspace, active, stale, onCase }: {
  workspace: Workspace | null; active: boolean; stale: boolean; onCase: (item: SupplyCase) => void;
}) {
  const [configuration, setConfiguration] = useState<ScenarioConfiguration | null>(null);
  const [runs, setRuns] = useState<ScenarioRun[]>([]);
  const [historyReady, setHistoryReady] = useState(false);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [preset, setPreset] = useState<'pandemic' | 'cyber-outage'>('pandemic');
  const [name, setName] = useState('Pandemic-like demand surge');
  const [medicineIds, setMedicineIds] = useState<string[]>([]);
  const [search, setSearch] = useState('');
  const [startDay, setStartDay] = useState(1);
  const [durationDays, setDurationDays] = useState(30);
  const [demandIncreasePercent, setDemand] = useState(50);
  const [receiptReductionPercent, setReduction] = useState(0);
  const [recovery, setRecovery] = useState<'lost' | 'catch-up'>('lost');
  const [consent, setConsent] = useState(false);
  const [submission, setSubmission] = useState<ScenarioParameters | null>(null);
  const [selectedRun, setSelectedRun] = useState<string | null>(() => scenarioRunId(new URL(window.location.href)));
  const [resultOpen, setResultOpen] = useState(() => scenarioRunId(new URL(window.location.href)) !== null);
  const [result, setResult] = useState<ScenarioResult | null>(null);
  const [resultError, setResultError] = useState<string | null>(null);
  const [resultActionError, setResultActionError] = useState<string | null>(null);
  const [resultLoading, setResultLoading] = useState(false);
  const [resultAttempt, setResultAttempt] = useState(0);
  const mounted = useRef(true);
  const resultDialog = useRef<HTMLDialogElement>(null);
  const resultHeading = useRef<HTMLHeadingElement>(null);
  const historyHeading = useRef<HTMLHeadingElement>(null);
  const resultTrigger = useRef<HTMLAnchorElement | null>(null);
  const medicines = workspace?.medicines ?? [];
  const source = workspace?.dataSource;
  const baselineReady = !stale && source?.provider === 'Fabric' && source.health === 'current' &&
    !!source.releaseId && !!source.sha256 && !!source.observedAt &&
    Date.now() - new Date(source.observedAt).getTime() < 86_400_000;
  const frozen = busy || submission !== null;
  const chosen = runs.find(run => run.id === selectedRun);
  const receiptCases = workspace?.cases.filter(item => item.receipt?.simulated) ?? [];

  useEffect(() => { mounted.current = true; return () => { mounted.current = false; }; }, []);
  useEffect(() => {
    if (!active) return;
    const controller = new AbortController();
    let running = false;
    const refresh = async () => {
      if (running) return;
      running = true;
      try {
        const config = await getScenarioConfiguration(controller.signal);
        if (controller.signal.aborted) return;
        setConfiguration(config);
        if (config.historyAvailable) {
          const next = await getScenarioRuns(controller.signal);
          if (controller.signal.aborted) return;
          setRuns(next);
          setSubmission(current => current && next.some(run => run.id === current.runId) ? null : current);
        }
        setHistoryReady(true);
        setLoadError(null);
      } catch (reason) {
        if (!controller.signal.aborted) { setHistoryReady(true); setLoadError(describe(reason)); }
      }
      finally { running = false; }
    };
    void refresh();
    const timer = setInterval(() => { void refresh(); }, 5000);
    return () => { controller.abort(); clearInterval(timer); };
  }, [active]);

  useEffect(() => {
    const restoreResultLocation = () => {
      const runId = scenarioRunId(new URL(window.location.href));
      setResultOpen(runId !== null);
      if (runId) { setSelectedRun(runId); setResultActionError(null); }
    };
    window.addEventListener('popstate', restoreResultLocation);
    return () => window.removeEventListener('popstate', restoreResultLocation);
  }, []);

  useEffect(() => {
    const dialog = resultDialog.current;
    if (!dialog) return;
    if (active && resultOpen) {
      if (!dialog.open) {
        dialog.showModal();
        resultHeading.current?.focus({ preventScroll: true });
      }
    } else if (dialog.open) {
      dialog.close();
      if (active) {
        const target = resultTrigger.current?.isConnected ? resultTrigger.current : historyHeading.current;
        const frame = requestAnimationFrame(() => target?.focus());
        return () => cancelAnimationFrame(frame);
      }
    }
  }, [active, resultOpen]);

  useEffect(() => {
    if (!active || !resultOpen) return;
    const root = document.documentElement;
    const previousOverflow = root.style.overflow;
    root.style.overflow = 'hidden';
    return () => { root.style.overflow = previousOverflow; };
  }, [active, resultOpen]);

  useEffect(() => {
    setResult(null);
    setResultError(null);
    setResultLoading(false);
    if (!active || !resultOpen || !selectedRun || chosen?.status !== 'completed') return;
    const controller = new AbortController();
    setResultLoading(true);
    void getScenarioResult(selectedRun, controller.signal).then(value => {
      if (!controller.signal.aborted) {
        if (value.runId !== selectedRun) throw new Error('The stored result does not match the selected run.');
        setResult(value);
      }
    }).catch(reason => {
      if (!controller.signal.aborted) setResultError(describe(reason));
    }).finally(() => { if (!controller.signal.aborted) setResultLoading(false); });
    return () => controller.abort();
  }, [selectedRun, chosen?.status, active, resultOpen, resultAttempt]);

  function openResult(event: MouseEvent<HTMLAnchorElement>, runId: string) {
    if (!shouldHandleNavigation(event)) return;
    event.preventDefault();
    resultTrigger.current = event.currentTarget;
    const currentState: unknown = window.history.state;
    const state = currentState && typeof currentState === 'object'
      ? { ...currentState, supplyguardScenarioResult: true }
      : { supplyguardScenarioResult: true };
    window.history.pushState(state, '', scenarioRunHref(new URL(window.location.href), runId));
    setSelectedRun(runId);
    setResultActionError(null);
    setResultOpen(true);
  }
  function closeResult() {
    const state: unknown = window.history.state;
    if (state && typeof state === 'object' && 'supplyguardScenarioResult' in state && state.supplyguardScenarioResult === true) {
      window.history.back();
    } else {
      window.history.replaceState(state, '', scenarioRunHref(new URL(window.location.href), null));
      setResultOpen(false);
    }
  }

  function choosePreset(value: typeof preset) {
    setPreset(value);
    setName(value === 'pandemic' ? 'Pandemic-like demand surge' : 'Cyber-related logistics outage');
    setDurationDays(30); setStartDay(1); setDemand(value === 'pandemic' ? 50 : 0);
    setReduction(value === 'cyber-outage' ? 100 : 0); setConsent(false);
  }
  async function submit() {
    if (!submission && (!configuration?.available || !baselineReady || !consent || !medicineIds.length)) return;
    const request = submission ?? {
      runId: crypto.randomUUID().replaceAll('-', ''), name: name.trim(), preset, medicineIds,
      baselineReleaseId: source!.releaseId!, baselineSha256: source!.sha256!, startDay, durationDays,
      demandIncreasePercent, receiptReductionPercent, recovery, computeConsent: consent,
    };
    setSubmission(request); setBusy(true); setError(null);
    try {
      const run = await startScenarioRun(request);
      if (!mounted.current) return;
      setRuns(current => [run, ...current.filter(item => item.id !== run.id)]);
      setSelectedRun(run.id); setSubmission(null); setConsent(false);
    } catch (reason) { if (mounted.current) setError(describe(reason)); }
    finally { if (mounted.current) setBusy(false); }
  }
  async function cancel(run: ScenarioRun) {
    setBusy(true); setError(null); setResultActionError(null);
    try {
      await cancelScenarioRun(run.id);
      const next = await getScenarioRuns();
      if (mounted.current) setRuns(next.map(item => item.id === run.id ? { ...item, cancelRequested: true } : item));
    } catch (reason) {
      if (mounted.current) {
        const message = describe(reason);
        setError(message);
        setResultActionError(message);
      }
    }
    finally { if (mounted.current) setBusy(false); }
  }
  const fieldChanged = () => { setConsent(false); };
  return <div className="scenario-workspace">
    {loadError && <p className="error" role="alert">Scenario connection/history unavailable: {loadError}</p>}
    {error && <p className="error" role="alert">{error}</p>}
    <div className="scenario-layout">
      <section className="panel scenario-builder" aria-labelledby="scenario-builder-title">
        <h2 id="scenario-builder-title">Create a disruption scenario</h2>
        <p>Start with a preset, then make the assumptions explicit. These are illustrative inputs, not COVID predictions or cyber-attack likelihood estimates.</p>
        {configuration && !configuration.available && <p className="scenario-runner-unavailable" role="status">{configuration.notice}</p>}
        <div className="scenario-presets" role="group" aria-label="Scenario presets">
          <button type="button" aria-pressed={preset === 'pandemic'} disabled={frozen} onClick={() => choosePreset('pandemic')}><strong>Pandemic-like demand surge</strong><small>Illustrative +50% usage for 30 days</small></button>
          <button type="button" aria-pressed={preset === 'cyber-outage'} disabled={frozen} onClick={() => choosePreset('cyber-outage')}><strong>Cyber-related logistics outage</strong><small>Stop selected receipts for exactly 30 days</small></button>
        </div>
        <form onSubmit={event => { event.preventDefault(); void submit(); }} onChange={event => { if (!(event.target instanceof HTMLInputElement) || event.target.id !== 'simulation-consent') fieldChanged(); }}>
          <fieldset disabled={frozen}>
            <label htmlFor="simulation-name">Scenario name</label><input id="simulation-name" value={name} onChange={event => setName(event.target.value)} maxLength={80} required />
            <fieldset className="scenario-medicines"><legend>Affected medicines ({medicineIds.length} selected)</legend>
              <label htmlFor="simulation-medicine-search">Find affected medicines</label><input id="simulation-medicine-search" type="search" value={search} onChange={event => setSearch(event.target.value)} placeholder="Name or code" />
              <div className="scenario-selection-actions"><button type="button" className="text-link" onClick={() => { setMedicineIds(medicines.map(m => m.id)); fieldChanged(); }}>Select all {medicines.length}</button><button type="button" className="text-link" onClick={() => { setMedicineIds([]); fieldChanged(); }}>Clear selection</button></div>
              <div className="scenario-medicine-options">{medicines.filter(item => `${item.product.name} ${item.id}`.toLowerCase().includes(search.toLowerCase())).map(item => <label key={item.id}><input type="checkbox" checked={medicineIds.includes(item.id)} onChange={event => setMedicineIds(current => event.target.checked ? [...current, item.id] : current.filter(id => id !== item.id))} /><span>{item.product.name}<small>{item.id} · {item.product.strength}</small></span></label>)}</div>
            </fieldset>
            <div className="scenario-fields">
              <label htmlFor="simulation-start">Start day in forecast<input id="simulation-start" type="number" min={1} max={182} required value={startDay} onChange={event => setStartDay(Number(event.target.value))} /></label>
              <label htmlFor="simulation-duration">Duration (calendar days)<input id="simulation-duration" type="number" min={1} max={Math.min(90, 183 - startDay)} required value={durationDays} onChange={event => setDurationDays(Number(event.target.value))} /></label>
              <label htmlFor="simulation-demand">Extra demand (%)<input id="simulation-demand" type="number" min={0} max={300} required value={demandIncreasePercent} onChange={event => setDemand(Number(event.target.value))} /></label>
              <label htmlFor="simulation-receipts">Receipts disrupted (%)<input id="simulation-receipts" type="number" min={0} max={100} required value={receiptReductionPercent} onChange={event => setReduction(Number(event.target.value))} /></label>
            </div>
            <label htmlFor="simulation-recovery">What happens to disrupted receipts?</label><select id="simulation-recovery" value={recovery} onChange={event => setRecovery(event.target.value as typeof recovery)}><option value="lost">Not delivered within the horizon</option><option value="catch-up">All caught up the day after the event</option></select>
            <p className="scenario-assumption">Daily timing is approximated from weekly totals. Catch-up is an explicit assumption, not a supplier commitment. Events ending on day 182 have no modelled recovery day.</p>
          </fieldset>
          <div className="scenario-baseline"><strong>Pinned synthetic baseline</strong><code>{source?.releaseId ?? 'No verified Fabric baseline'}</code><small>{source?.observedAt ? `Snapshot ${date(source.observedAt)}` : 'Snapshot date unavailable'}</small>{!baselineReady && <p>A verified Fabric snapshot is required. Reload if its source is unavailable.</p>}</div>
          <label className="scenario-consent"><input id="simulation-consent" type="checkbox" checked={consent} disabled={frozen || !configuration?.available || !baselineReady} onChange={event => setConsent(event.target.checked)} />I confirm this run uses paid Fabric compute. Results are hypothetical and do not change operational data. {configuration?.costPolicy === 'standingF2Only'
            ? 'Standing approval is for the existing F2 only; billing switches are not automatically rechecked and there is no automatic scaling. Already-active capacity stays on; only capacity resumed for this run is paused afterwards.'
            : 'A current operator check of billing switches is required. Already-active capacity stays on; only owned capacity is paused after work finishes.'}</label>
          <button className="button primary" type="submit" disabled={busy || (!submission && (!configuration?.available || !baselineReady || !consent || !medicineIds.length || !name.trim()))}>{busy ? 'Submitting…' : submission ? 'Retry the same submission' : 'Run scenario in Fabric'}</button>
          {submission && <p className="scenario-assumption" role="status">Submission {submission.runId} is not yet confirmed. Inputs are locked to avoid duplicate paid runs. Retry this same request or wait for history to reconcile.</p>}
        </form>
      </section>
      <section className="panel scenario-history" aria-labelledby="scenario-history-title">
        <h2 id="scenario-history-title" ref={historyHeading} tabIndex={-1}>Scenario run history</h2><p>These are Fabric what-if runs, not recorded case-action receipts.</p>
        {!configuration?.historyAvailable ? <p className="empty">Run history will be available when the protected scenario service is connected.</p> : runs.length === 0 ? <p className="empty">No stored what-if runs yet.</p> : <div className="scenario-run-list">{runs.map(run => <article key={run.id} className={selectedRun === run.id ? 'scenario-run selected' : 'scenario-run'}><a href={scenarioRunHref(new URL(window.location.href), run.id)} onClick={event => openResult(event, run.id)}><strong>{run.parameters.name}</strong><span className={`run-status run-${run.status}`}>{readable(run.status)}</span><small>{date(run.createdAt)} · {run.parameters.medicineIds.length} {run.parameters.medicineIds.length === 1 ? 'medicine' : 'medicines'}</small><code>{run.parameters.baselineReleaseId}</code><span className="scenario-run-link">{run.status === 'completed' ? 'View results' : 'View run details'} <span aria-hidden="true">→</span></span></a>{run.ownsCapacity && <p>Capacity ownership retained until cleanup is verified. Compute may still be billable.</p>}{run.error && <p className="scenario-run-error" role="status">{run.error}</p>}{!terminal(run.status) && <button className="button secondary" disabled={busy || run.cancelRequested} onClick={() => void cancel(run)}>{run.cancelRequested ? 'Cancellation requested' : 'Cancel run'}</button>}{run.status === 'cleanupRequired' && <p className="scenario-run-error">Operator action is required to reconcile the job and capacity. Do not start a duplicate run.</p>}</article>)}</div>}
      </section>
    </div>
    <section className="panel receipt-history" aria-labelledby="receipt-history-title"><h2 id="receipt-history-title">Recorded case-action simulations</h2><p>The old “Completed simulations” metric counted these receipts: a reviewer approved a case and explicitly recorded a simulated action. They do not model a pandemic or logistics outage, and they did not move stock or send messages.</p>
      {!workspace ? <p>Case-action receipt history is unavailable until the operational workspace loads. This does not prevent viewing separately stored scenario runs.</p> : receiptCases.length === 0 ? <p>No recorded case-action simulation receipts.</p> : receiptCases.map(item => <button className="receipt-history-row" key={item.id} onClick={() => onCase(item)}><strong>{item.product.name}</strong><span>{date(item.receipt!.at)}</span><code>{item.receipt!.id}</code><span>Review receipt →</span></button>)}
    </section>
    <dialog ref={resultDialog} className="scenario-result-dialog" aria-labelledby="scenario-result-title" onCancel={event => { event.preventDefault(); closeResult(); }}>
      <div className="scenario-result-page">
        <button className="button secondary scenario-result-back" type="button" onClick={closeResult}><span aria-hidden="true">←</span> Back to simulations</button>
        <header className="scenario-result-header">
          <span className="scenario-result-eyebrow">Scenario output</span>
          <h1 id="scenario-result-title" ref={resultHeading} tabIndex={-1}>{chosen?.parameters.name ?? 'Scenario run'}</h1>
          {chosen && <div className="scenario-result-meta"><span className={`run-status run-${chosen.status}`}>{readable(chosen.status)}</span><span>{date(chosen.createdAt)}</span><span>{chosen.parameters.medicineIds.length} {chosen.parameters.medicineIds.length === 1 ? 'medicine' : 'medicines'}</span></div>}
        </header>
        {loadError && <p className="error" role="alert">Scenario history could not be refreshed: {loadError}</p>}
        {resultActionError && <p className="error" role="alert">Cancellation was not confirmed: {resultActionError}</p>}
        {!chosen ? <section className="panel scenario-results">
          <p role="status">{loadError ? 'The selected run cannot be loaded until history is available.' : !historyReady ? 'Loading scenario run…' : !configuration?.historyAvailable ? configuration?.notice ?? 'Scenario history is unavailable.' : 'This run is not available in your scenario history.'}</p>
        </section> : <section className="panel scenario-results" aria-labelledby="scenario-results-title">
          <h2 id="scenario-results-title">{chosen.status === 'completed' ? 'Baseline versus scenario' : 'Run details'}</h2>
          {chosen.error && <p className="error" role="alert">{chosen.error}</p>}
          {chosen.ownsCapacity && <p className="scenario-result-warning">Capacity ownership is retained until cleanup is verified. Compute may still be billable.</p>}
          {chosen.status === 'cleanupRequired' && <p className="scenario-result-warning">Operator action is required to reconcile the job and capacity. Do not start a duplicate run.</p>}
          {resultError && <><p className="error" role="alert">Could not load verified results: {resultError}</p><button className="button secondary" type="button" onClick={() => setResultAttempt(current => current + 1)}>Retry loading results</button></>}
          {result && result.runId === chosen.id ? <ResultView key={result.runId} result={result} currentBaseline={source?.releaseId ?? null} />
            : !resultError && <p role="status">{chosen.status === 'completed' || resultLoading ? 'Loading verified Fabric results…'
              : chosen.status === 'failed' ? 'This run failed, so no verified comparison is available.'
                : chosen.status === 'cancelled' ? 'This run was cancelled, so no verified comparison is available.'
                  : chosen.status === 'cleanupRequired' ? 'Results cannot be shown until cleanup is reconciled.'
                    : 'Results will appear automatically after Fabric finishes and capacity cleanup is confirmed.'}</p>}
          {!terminal(chosen.status) && <button className="button secondary" type="button" disabled={busy || chosen.cancelRequested} onClick={() => void cancel(chosen)}>{chosen.cancelRequested ? 'Cancellation requested' : 'Cancel run'}</button>}
        </section>}
      </div>
    </dialog>
  </div>;
}

function ResultView({ result, currentBaseline }: { result: ScenarioResult; currentBaseline: string | null }) {
  const [selected, setSelected] = useState(result.assumptions.medicineIds[0]);
  const item = result.medicines.find(m => m.medicineId === selected) ?? result.medicines[0];
  const affected = result.medicines.filter(m => m.selected);
  const earlier = affected.filter(m => m.scenarioFirstShortfallDay !== null &&
    (m.baselineFirstShortfallDay === null || m.scenarioFirstShortfallDay < m.baselineFirstShortfallDay)).length;
  const day = (value: number | null) => value === null ? 'None in horizon' : value === 0 ? 'Already at zero' : `Day ${value}`;
  if (!item) return <p className="error" role="alert">The stored scenario has no medicine results.</p>;
  return <>
    <div className="scenario-result-summary" role="group" aria-label="Scenario summary">
      <div><strong>{affected.length}</strong><span>Selected medicines</span></div>
      <div><strong>{earlier}</strong><span>Reach shortfall earlier</span></div>
      <div><strong>{result.horizonDays}</strong><span>Days in forecast</span></div>
    </div>
    <p className="scenario-result-context">Hypothetical results pinned to baseline <code>{result.baselineReleaseId}</code>.{currentBaseline !== result.baselineReleaseId && ' This is a historical run, not the current operational publication.'}</p>
    <figure className="scenario-chart-panel">
      <div className="scenario-chart-heading">
        <div><h3>Stock trajectory</h3><p>Compare the baseline with the hypothetical scenario.</p></div>
        <div className="scenario-chart-control"><label htmlFor="scenario-chart-medicine">Compare a medicine</label><select id="scenario-chart-medicine" value={item.medicineId} onChange={event => setSelected(event.target.value)}>{result.medicines.map(m => <option key={m.medicineId} value={m.medicineId}>{m.name}{m.selected ? ' (affected)' : ' (unchanged control)'}</option>)}</select></div>
      </div>
      <StockTrajectory item={item} horizonDays={result.horizonDays} />
      <figcaption className="scenario-chart-key"><span className="scenario-key-baseline">Baseline</span><span className="scenario-key-impact">Hypothetical scenario</span><span>Zero = no spare stock; below zero = cumulative unmet units</span></figcaption>
    </figure>
    <h3 className="scenario-table-title">Medicine impacts</h3>
    <p className="scenario-table-description">Medicine-specific impacts over {result.horizonDays} days. Units differ by medicine and are not doses. <span className="scenario-table-hint">Scroll sideways to see all columns.</span></p>
    <div className="scenario-shortfall-key" aria-label="Medicine shortfall colour key">
      <span>Earliest shortfall in baseline or scenario:</span>
      <span className="scenario-band scenario-band--red">Red: 0–7 days</span>
      <span className="scenario-band scenario-band--yellow">Yellow: 8–29 days</span>
      <span className="scenario-band scenario-band--green">Green: 30+ days{result.horizonDays >= 29 ? ' or none in forecast' : ''}</span>
      {result.horizonDays < 29 && <span>None within this shorter forecast is unclassified.</span>}
    </div>
    <div className="table-scroll scenario-table-scroll" tabIndex={0} role="region" aria-label="Medicine impact table, scroll horizontally"><table><caption className="sr-only">Medicine-specific impacts over {result.horizonDays} days. Units differ by medicine and are not doses. Medicine colours indicate the earliest baseline or scenario shortfall.</caption><thead><tr><th>Selected medicine</th><th>Baseline first shortfall</th><th>Scenario first shortfall</th><th>Deficit days: baseline / scenario</th><th>Peak unmet units: baseline / scenario</th><th>Pending catch-up outside horizon</th></tr></thead><tbody>{affected.map(m => {
      const band = scenarioShortfallBand(m.baselineFirstShortfallDay, m.scenarioFirstShortfallDay, result.horizonDays);
      const noShortfall = m.baselineFirstShortfallDay === null && m.scenarioFirstShortfallDay === null;
      const label = band === 'red' ? '0–7 days' : band === 'yellow' ? '8–29 days'
        : noShortfall ? 'No shortfall in forecast' : '30+ days';
      return <tr key={m.medicineId}><th className={`scenario-band scenario-band--${band}`} scope="row"><span className="scenario-medicine-name">{m.name}</span><span className="scenario-medicine-band">{label}</span></th><td>{day(m.baselineFirstShortfallDay)}</td><td>{day(m.scenarioFirstShortfallDay)}</td><td>{m.baselineDeficitDays} / {m.scenarioDeficitDays}</td><td>{Math.round(m.baselinePeakUnmetUnits).toLocaleString('en-GB')} / {Math.round(m.scenarioPeakUnmetUnits).toLocaleString('en-GB')}</td><td>{Math.round(m.pendingCatchUpUnits).toLocaleString('en-GB')}</td></tr>;
    })}</tbody></table></div>
    <details className="scenario-result-evidence"><summary>Inputs, provenance and limitations</summary><p>Engine {result.engineVersion}; observed {date(result.observedAt)}. Selected baseline SHA-256:</p><code>{result.baselineSha256}</code><p>Event days {result.assumptions.startDay}–{result.assumptions.startDay + result.assumptions.durationDays - 1}; demand +{result.assumptions.demandIncreasePercent}%; receipts reduced {result.assumptions.receiptReductionPercent}%; recovery: {result.assumptions.recovery}.</p><ul>{result.limitations.map(text => <li key={text}>{text}</li>)}</ul></details>
  </>;
}

function StockTrajectory({ item, horizonDays }: { item: ScenarioResult['medicines'][number]; horizonDays: number }) {
  const [day, setDay] = useState(0);
  const min = Math.min(0, ...item.baselineBalances, ...item.scenarioBalances);
  const max = Math.max(1, ...item.baselineBalances, ...item.scenarioBalances);
  const x = (index: number) => index / horizonDays * 100;
  const y = (value: number) => (max - value) / (max - min) * 100;
  const points = (values: number[]) => values.map((value, index) => `${x(index)},${y(value)}`).join(' ');
  const axisValue = (value: number) => value.toLocaleString('en-GB', { maximumFractionDigits: 2 });
  const zeroPosition = y(0);
  const baseline = item.baselineBalances[day];
  const scenario = item.scenarioBalances[day];
  const selectPointerDay = (event: PointerEvent<HTMLDivElement>) => {
    const { left, width } = event.currentTarget.getBoundingClientRect();
    if (width > 0) setDay(Math.round(Math.min(1, Math.max(0, (event.clientX - left) / width)) * horizonDays));
  };
  return <>
    <div className="scenario-chart-readout">
      <strong>Day {day}</strong>
      <span>Baseline <b>{axisValue(baseline)}</b></span>
      <span>Scenario <b>{axisValue(scenario)}</b></span>
    </div>
    <div className="scenario-chart-axis-title">Net stock (units)</div>
    <div className="scenario-chart-grid">
      <div className="scenario-chart-y" aria-hidden="true"><span>{axisValue(max)}</span>{min < 0 && zeroPosition > 8 && zeroPosition < 92 && <span className="scenario-chart-zero" style={{ top: `${zeroPosition}%` }}>0</span>}<span>{axisValue(min)}</span></div>
      <div className="scenario-chart-plot" onPointerMove={event => { if (event.pointerType === 'mouse') selectPointerDay(event); }}
        onPointerUp={event => { if (event.pointerType !== 'mouse') selectPointerDay(event); }}>
        <svg className="scenario-chart" viewBox="0 0 100 100" preserveAspectRatio="none" role="img" aria-label={`Baseline and hypothetical scenario net stock for ${item.name} over ${horizonDays} days. Values below zero represent cumulative unmet units.`}>
          <title>Daily net stock: solid baseline, dashed scenario</title>
          <line className="scenario-zero-line" x1={0} x2={100} y1={zeroPosition} y2={zeroPosition} vectorEffect="non-scaling-stroke" />
          <polyline className="scenario-baseline-line" points={points(item.baselineBalances)} vectorEffect="non-scaling-stroke" />
          <polyline className="scenario-impact-line" points={points(item.scenarioBalances)} vectorEffect="non-scaling-stroke" />
        </svg>
        <div className="scenario-chart-guide" style={{ left: `${x(day)}%` }} aria-hidden="true">
          <span className="scenario-chart-marker baseline" style={{ top: `${y(baseline)}%` }} />
          <span className="scenario-chart-marker impact" style={{ top: `${y(scenario)}%` }} />
        </div>
        <input className="sr-only" type="range" min={0} max={horizonDays} value={day} onChange={event => setDay(event.target.valueAsNumber)}
          aria-label={`Forecast day for ${item.name}`} aria-valuetext={`Day ${day}: baseline ${axisValue(baseline)} units, scenario ${axisValue(scenario)} units`} />
      </div>
      <span aria-hidden="true" />
      <div className="scenario-chart-x"><span>Day 0</span><span>Day {horizonDays}</span></div>
    </div>
    <p className="scenario-chart-hint">Move across the chart or tap to inspect a day. Use the arrow keys when the chart is focused.</p>
  </>;
}
