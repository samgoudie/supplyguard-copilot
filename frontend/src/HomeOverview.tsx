import type { OperationalSummary } from './operational-summary';
import { cumulativeForecastRisks, SHORTAGE_WARNING_WEEKS, sixMonthWarningWindows } from './operational-summary';
import './home-overview.css';

function MetricChart({ values, label, unit, period, example = false }: {
  values: number[]; label: string; unit: string; period: string; example?: boolean;
}) {
  const max = Math.max(1, ...values);
  const points = values.map((value, index) =>
    `${20 + index * 138 / (values.length - 1)},${54 - value * 44 / max}`).join(' ');
  const steps = values.map((value, index) => index === 0
    ? `M20 ${54 - value * 44 / max}`
    : `H${20 + index * 138 / (values.length - 1)} V${54 - value * 44 / max}`).join(' ');
  const description = example
    ? `${label}: illustrative trend only, not observed history.`
    : `${label}: cumulative medicines with a first projected shortfall, ${values.map((value, week) => `week ${week}: ${value}`).join(', ')}.`;
  return <div className="home-metric-chart">
    <svg viewBox="0 0 165 73" role="img" aria-label={description}>
      <path d="M20 8V54H159" className="home-chart-axis" />
      <text x="16" y="12" textAnchor="end">{max}</text>
      <text x="16" y="57" textAnchor="end">0</text>
      {example ? <polyline points={points} className="home-chart-line" /> : <path d={steps} className="home-chart-line" />}
      <text x="20" y="69">0</text><text x="158" y="69" textAnchor="end">{example ? '6' : '26'}</text>
    </svg>
    <span className="home-chart-labels"><span>{unit}</span><span>{period}</span></span>
  </div>;
}

export default function HomeOverview({ summary, stale, onWatchlist, onCases, onForecast }: {
  summary: OperationalSummary;
  stale: boolean;
  onWatchlist: () => void;
  onCases: () => void;
  onForecast: (id: string) => void;
}) {
  const windows = sixMonthWarningWindows(summary.preventionRows);
  const timeline = [
    { label: 'Weeks 1–8', timing: 'Sooner', count: windows.weeks1To8 },
    { label: 'Weeks 9–17', timing: 'Mid-term', count: windows.weeks9To17 },
    { label: 'Weeks 18–26', timing: 'Later', count: windows.weeks18To26 },
  ];
  const max = Math.max(1, ...timeline.map(item => item.count));
  const riskCount = timeline.reduce((count, item) => count + item.count, 0);
  const forecastTrend = cumulativeForecastRisks(summary.preventionRows);
  const pendingCount = summary.humanReviewCases.length;
  const shortageTone = stale || summary.medicineCount === 0 ? 'unavailable'
    : summary.existingShortages > 0 ? 'critical' : 'clear';
  const reviewTone = stale ? 'unavailable' : pendingCount > 0 ? 'critical' : 'clear';
  const priorities = summary.preventionRows.filter(row => row.state === 'shortage' || row.state === 'unknown'
    || row.state === 'forecast' && row.week !== null && row.week <= 26)
    .sort((a, b) => {
      const rank = (state: typeof a.state) => state === 'shortage' ? 0 : state === 'forecast' ? 1 : 2;
      return rank(a.state) - rank(b.state) || (a.week ?? Infinity) - (b.week ?? Infinity) || a.name.localeCompare(b.name, 'en');
    });

  return <div className="home-overview">
    <div className="home-metrics">
      <button className={`home-metric home-metric--shortage home-metric--${shortageTone}`} onClick={onWatchlist}>
        <span>Recorded shortages</span><div className="home-metric-content"><div className="home-metric-stat"><strong>{stale ? '—' : summary.existingShortages}</strong><small>{stale ? 'Shortage status unavailable' : summary.medicineCount === 0 ? 'No stock data available' : summary.existingShortages > 0 ? 'Medicines with no stock' : 'No medicines out of stock'}</small></div>
          {!stale && <MetricChart values={[3, 3, 2, 3, 2, 1, 1]} label="Shortages" unit="Medicines" period="Weeks" example />}</div><b>Medicine outlook <span aria-hidden="true">→</span></b>
      </button>
      <button className="home-metric home-metric--forecast" onClick={onWatchlist}>
        <span>Forecast risks</span><div className="home-metric-content"><div className="home-metric-stat"><strong>{stale ? '—' : riskCount}</strong><small>Shortfall within six months</small></div>
          {!stale && summary.preventionRows.some(row => row.forecastComplete) && <MetricChart values={forecastTrend} label="Forecast risks" unit="Medicines" period="Weeks" />}</div><b>Medicine outlook <span aria-hidden="true">→</span></b>
      </button>
      <button className={`home-metric home-metric--cases home-metric--${reviewTone}`} onClick={onCases}>
        <span>Human review</span><div className="home-metric-content"><div className="home-metric-stat"><strong>{stale ? '—' : pendingCount}</strong><small>{stale ? 'Review status unavailable' : pendingCount > 0 ? 'Cases requiring human review' : 'No cases requiring human review'}</small></div>
          {!stale && <MetricChart values={[1, 2, 2, 3, 2, 3, 2]} label="Human review" unit="Cases" period="Weeks" example />}</div><b>Open cases <span aria-hidden="true">→</span></b>
      </button>
    </div>
    <div className="home-grid">
      <section className="home-panel home-attention" aria-labelledby="home-attention-title">
        <div className="home-panel-heading"><div><span className="home-eyebrow">Your next steps</span><h2 id="home-attention-title">Needs a closer look</h2></div>
          <button className="home-link" onClick={onWatchlist}>Medicine outlook <span aria-hidden="true">→</span></button></div>
        <p>Recorded shortages first, followed by the nearest forecast risks.</p>
        {stale ? <p className="home-empty">Review the source status before using these signals.</p>
          : priorities.length === 0 ? <p className="home-empty">No medicines match these criteria in the snapshot. This does not guarantee future supply.</p>
          : <div className="home-priorities">{priorities.slice(0, 4).map(row => <button key={row.medicineId} className={`home-priority home-priority--${row.state}${row.state === 'forecast' && row.week !== null && row.week <= SHORTAGE_WARNING_WEEKS ? ' home-priority--sooner' : ''}`} onClick={() => onForecast(row.medicineId)}>
            <span className={`home-priority-marker home-priority-marker--${row.state}`} aria-hidden="true" />
            <span className="home-priority-name"><strong>{row.name}</strong><small>{row.formulation}</small></span>
            <span className="home-priority-status"><strong>{row.state === 'shortage' ? 'No stock recorded' : row.state === 'unknown' ? 'Forecast incomplete' : `Shortfall · week ${row.week}`}</strong>
              <small>{row.state === 'shortage' ? 'At the snapshot' : row.state === 'unknown' ? 'Evidence needs review' : 'Relative to snapshot'}</small></span>
            <span className="home-arrow" aria-hidden="true">↗</span>
          </button>)}</div>}
        {!stale && summary.unknownForecasts > 0 && <p className="home-evidence">{summary.unknownForecasts} medicines have incomplete forecasts. Review them in Medicine outlook.</p>}
      </section>
      <section className="home-panel home-timeline" aria-labelledby="home-timeline-title">
        <span className="home-eyebrow">Look ahead</span><h2 id="home-timeline-title">6-month outlook</h2>
        <p>First projected shortfall for medicines with stock, over 26 weeks from the snapshot.</p>
        <div className="home-timeline-bars">
          {timeline.map(item => <div className="home-timeline-row" key={item.label}>
            <span>{item.label}<small>{item.timing}</small></span><div className="home-bar" aria-hidden="true"><div style={{ width: `${stale ? 0 : item.count / max * 100}%` }} /></div>
            <strong>{stale ? '—' : item.count}</strong><small>medicines</small>
          </div>)}
        </div>
        <p className="home-timeline-note">Colours indicate forecast timing, not confirmed shortage severity. Incomplete forecasts are excluded. Deliveries are assumed; these are not probabilities.</p>
      </section>
    </div>
  </div>;
}
