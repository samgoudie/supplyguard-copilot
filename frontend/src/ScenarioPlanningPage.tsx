import { useEffect, useRef, useState } from 'react';
import { cancelScenarioRun, getScenarioConfiguration, getScenarioResult, getScenarioRuns, startScenarioRun } from './api';
import type { ScenarioConfiguration, ScenarioParameters, ScenarioResult, ScenarioRun, SupplyCase, Workspace } from './contracts';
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
  const [selectedRun, setSelectedRun] = useState<string | null>(null);
  const [result, setResult] = useState<ScenarioResult | null>(null);
  const [resultError, setResultError] = useState<string | null>(null);
  const [resultLoading, setResultLoading] = useState(false);
  const mounted = useRef(true);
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
        setLoadError(null);
      } catch (reason) { if (!controller.signal.aborted) setLoadError(describe(reason)); }
      finally { running = false; }
    };
    void refresh();
    const timer = setInterval(() => { void refresh(); }, 5000);
    return () => { controller.abort(); clearInterval(timer); };
  }, [active]);

  useEffect(() => {
    setResult(null);
    setResultError(null);
    setResultLoading(false);
    if (!active || !selectedRun || chosen?.status !== 'completed') return;
    const controller = new AbortController();
    setResultLoading(true);
    void getScenarioResult(selectedRun, controller.signal).then(value => {
      if (!controller.signal.aborted) setResult(value);
    }).catch(reason => {
      if (!controller.signal.aborted) setResultError(describe(reason));
    }).finally(() => { if (!controller.signal.aborted) setResultLoading(false); });
    return () => controller.abort();
  }, [selectedRun, chosen?.status, active]);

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
    setBusy(true); setError(null);
    try {
      await cancelScenarioRun(run.id);
      const next = await getScenarioRuns();
      if (mounted.current) setRuns(next.map(item => item.id === run.id ? { ...item, cancelRequested: true } : item));
    } catch (reason) { if (mounted.current) setError(describe(reason)); }
    finally { if (mounted.current) setBusy(false); }
  }
  const fieldChanged = () => { setConsent(false); };
  return <div className="scenario-workspace">
    <div className="scenario-boundary"><strong>Hypothetical scenario planning, separate from operational data.</strong><p>Fabric generates and stores each what-if run against a pinned baseline. No case, approval, order, message or operational publication is changed.</p></div>
    <div className="scenario-connection" role="status">{configuration?.notice ?? 'Checking the Fabric scenario connection…'}</div>
    {loadError && <p className="error" role="alert">Scenario connection/history unavailable: {loadError}</p>}
    {error && <p className="error" role="alert">{error}</p>}
    <div className="scenario-layout">
      <section className="panel scenario-builder" aria-labelledby="scenario-builder-title">
        <h2 id="scenario-builder-title">Create a disruption scenario</h2>
        <p>Start with a preset, then make the assumptions explicit. These are illustrative inputs, not COVID predictions or cyber-attack likelihood estimates.</p>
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
          <label className="scenario-consent"><input id="simulation-consent" type="checkbox" checked={consent} disabled={frozen || !configuration?.available || !baselineReady} onChange={event => setConsent(event.target.checked)} />I confirm this run uses paid Fabric compute. Results remain hypothetical. {configuration?.costPolicy === 'standingF2Only'
            ? 'Already-running chat capacity stays on; only capacity resumed for this run is paused afterwards.'
            : 'Owned capacity is paused after work finishes.'}</label>
          <button className="button primary" type="submit" disabled={busy || (!submission && (!configuration?.available || !baselineReady || !consent || !medicineIds.length || !name.trim()))}>{busy ? 'Submitting…' : submission ? 'Retry the same submission' : 'Run scenario in Fabric'}</button>
          {submission && <p className="scenario-assumption" role="status">Submission {submission.runId} is not yet confirmed. Inputs are locked to avoid duplicate paid runs. Retry this same request or wait for history to reconcile.</p>}
        </form>
      </section>
      <section className="panel scenario-history" aria-labelledby="scenario-history-title">
        <h2 id="scenario-history-title">Scenario run history</h2><p>These are Fabric what-if runs, not recorded case-action receipts.</p>
        {!configuration?.historyAvailable ? <p className="empty">Run history will be available when the protected scenario service is connected.</p> : runs.length === 0 ? <p className="empty">No stored what-if runs yet.</p> : <div className="scenario-run-list">{runs.map(run => <article key={run.id} className={selectedRun === run.id ? 'scenario-run selected' : 'scenario-run'}><button type="button" onClick={() => setSelectedRun(run.id)} aria-pressed={selectedRun === run.id}><strong>{run.parameters.name}</strong><span className={`run-status run-${run.status}`}>{readable(run.status)}</span><small>{date(run.createdAt)} · {run.parameters.medicineIds.length} medicines</small><code>{run.parameters.baselineReleaseId}</code></button>{run.ownsCapacity && <p>Capacity ownership retained until cleanup is verified. Compute may still be billable.</p>}{run.error && <p className="scenario-run-error" role="status">{run.error}</p>}{!terminal(run.status) && <button className="button secondary" disabled={busy || run.cancelRequested} onClick={() => void cancel(run)}>{run.cancelRequested ? 'Cancellation requested' : 'Cancel run'}</button>}{run.status === 'cleanupRequired' && <p className="scenario-run-error">Operator action is required to reconcile the job and capacity. Do not start a duplicate run.</p>}</article>)}</div>}
      </section>
    </div>
    {chosen && <section className="panel scenario-results" aria-labelledby="scenario-results-title"><h2 id="scenario-results-title">Baseline versus scenario: {chosen.parameters.name}</h2>
      {resultLoading && <p role="status">Loading verified Fabric results…</p>}{resultError && <p className="error" role="alert">{resultError}</p>}
      {result ? <ResultView key={result.runId} result={result} currentBaseline={source?.releaseId ?? null} /> : !resultLoading && !resultError && <p>{chosen.status === 'completed' ? 'Select the completed run to load its verified results.' : 'Verified comparisons appear only after Fabric finishes and capacity cleanup is confirmed.'}</p>}
    </section>}
    <section className="panel receipt-history" aria-labelledby="receipt-history-title"><h2 id="receipt-history-title">Recorded case-action simulations</h2><p>The old “Completed simulations” metric counted these receipts: a reviewer approved a case and explicitly recorded a simulated action. They do not model a pandemic or logistics outage, and they did not move stock or send messages.</p>
      {!workspace ? <p>Case-action receipt history is unavailable until the operational workspace loads. This does not prevent viewing separately stored scenario runs.</p> : receiptCases.length === 0 ? <p>No recorded case-action simulation receipts.</p> : receiptCases.map(item => <button className="receipt-history-row" key={item.id} onClick={() => onCase(item)}><strong>{item.product.name}</strong><span>{date(item.receipt!.at)}</span><code>{item.receipt!.id}</code><span>Review receipt →</span></button>)}
    </section>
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
  const min = Math.min(0, ...item.baselineBalances, ...item.scenarioBalances);
  const max = Math.max(1, ...item.baselineBalances, ...item.scenarioBalances);
  const y = (value: number) => 18 + (max - value) / (max - min) * 164;
  const points = (values: number[]) => values.map((value, index) => `${48 + index / result.horizonDays * 600},${y(value)}`).join(' ');
  return <>
    <p className="scenario-boundary"><strong>{affected.length} selected medicines; {earlier} reach a shortfall earlier than baseline.</strong> Results are pinned to {result.baselineReleaseId}.{currentBaseline !== result.baselineReleaseId && ' This is a historical run, not the current operational publication.'}</p>
    <label htmlFor="scenario-chart-medicine">Compare a medicine</label><select id="scenario-chart-medicine" value={item.medicineId} onChange={event => setSelected(event.target.value)}>{result.medicines.map(m => <option key={m.medicineId} value={m.medicineId}>{m.name}{m.selected ? ' (affected)' : ' (unchanged control)'}</option>)}</select>
    <svg className="scenario-chart" viewBox="0 0 680 220" role="img" aria-label={`Baseline and hypothetical scenario net stock for ${item.name}`}><title>Daily net stock: solid baseline, dashed scenario</title><line className="chart-stockout" x1={48} x2={648} y1={y(0)} y2={y(0)} /><polyline className="scenario-baseline-line" points={points(item.baselineBalances)} /><polyline className="scenario-impact-line" points={points(item.scenarioBalances)} /><text x={48} y={210}>Day 0</text><text x={648} y={210} textAnchor="end">Day 182</text><text x={44} y={y(0) + 4} textAnchor="end">0</text></svg>
    <p className="scenario-chart-key"><span>━━ Baseline</span><span>┄┄ Hypothetical scenario</span><span>Zero line = no spare stock; below zero = cumulative unmet units</span></p>
    <div className="table-scroll"><table><caption>Medicine-specific impacts over 182 days. Units differ by medicine and are not doses.</caption><thead><tr><th>Selected medicine</th><th>Baseline first shortfall</th><th>Scenario first shortfall</th><th>Deficit days: baseline / scenario</th><th>Peak unmet units: baseline / scenario</th><th>Pending catch-up outside horizon</th></tr></thead><tbody>{affected.map(m => <tr key={m.medicineId}><th scope="row">{m.name}</th><td>{day(m.baselineFirstShortfallDay)}</td><td>{day(m.scenarioFirstShortfallDay)}</td><td>{m.baselineDeficitDays} / {m.scenarioDeficitDays}</td><td>{Math.round(m.baselinePeakUnmetUnits).toLocaleString('en-GB')} / {Math.round(m.scenarioPeakUnmetUnits).toLocaleString('en-GB')}</td><td>{Math.round(m.pendingCatchUpUnits).toLocaleString('en-GB')}</td></tr>)}</tbody></table></div>
    <details className="scenario-result-evidence"><summary>Inputs, provenance and limitations</summary><p>Engine {result.engineVersion}; observed {date(result.observedAt)}. Selected baseline SHA-256:</p><code>{result.baselineSha256}</code><p>Event days {result.assumptions.startDay}–{result.assumptions.startDay + result.assumptions.durationDays - 1}; demand +{result.assumptions.demandIncreasePercent}%; receipts reduced {result.assumptions.receiptReductionPercent}%; recovery: {result.assumptions.recovery}.</p><ul>{result.limitations.map(text => <li key={text}>{text}</li>)}</ul></details>
  </>;
}
