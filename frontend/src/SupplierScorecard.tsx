import type { SupplyCase } from './contracts';
import { evaluateSuppliers, supplierWeights } from './supplier-evaluation';
import { supplierDisplayName } from './supplier-label';
import './supplier-scorecard.css';

const number = new Intl.NumberFormat('en-GB', { maximumFractionDigits: 1 });
const timestamp = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeStyle: 'short' });

export default function SupplierScorecard({ item, historical }: { item: SupplyCase; historical: boolean }) {
  const { rows, ranked, recommendation, stockTarget, daysUntilStockout } = evaluateSuppliers(item);
  if (!rows.length) return <p className="muted">No alternatives checked yet.</p>;

  const rankedIds = new Set(ranked.map(row => row.candidate.id));
  const ordered = [...ranked, ...rows.filter(row => !rankedIds.has(row.candidate.id))];
  return <div className="supplier-scorecard">
    {recommendation ? <div className="supplier-recommendation">
      <span className="eyebrow">{historical ? 'Historical comparison' : recommendation.timing === 'at-or-after' ? 'Fallback supplier for review'
        : recommendation.timing === 'unknown' ? 'Highest-scoring supplier for review' : 'Recommended supplier for review'}</span>
      <strong>{supplierDisplayName(recommendation.candidate.supplier)}</strong>
      {(!historical || recommendation.timing !== 'unknown') && <p>{recommendation.timing === 'before'
        ? `Recorded lead time of ${number.format(recommendation.candidate.leadDays)} days was shorter than the projected time to shortfall at assessment.`
        : recommendation.timing === 'at-or-after'
          ? 'No scored, eligible supplier was projected to arrive before the shortfall. This fallback would not prevent the projected gap.'
          : 'No usable shortfall deadline was recorded for this comparison. Delivery in time for a shortage is not confirmed.'}
        {' '}{historical ? 'Not a current recommendation.' : 'Verify terms and availability before acting.'}</p>}
    </div> : <p className="callout">{historical ? 'Historical comparison only. ' : ''}No eligible supplier has both available stock and enough data to rank.</p>}
    <p className="muted">The lead supplier is highlighted; arrival before the projected shortfall takes priority over score. Select a score to see its breakdown. Scores use recorded case inputs and labelled scenario assumptions. They do not change the case proposal or authorise a purchase.</p>
    <div className="supplier-score-list">
      {ordered.map(row => {
        const { candidate, score, metrics, priceIndex, recordedPrice } = row;
        const supplier = supplierDisplayName(candidate.supplier);
        const observed = new Date(candidate.observedAt);
        const status = !candidate.eligible ? 'Rejected · not ranked' : !row.canRank ? 'No confirmed stock · not ranked'
          : score === null ? 'Insufficient data · not ranked' : row === recommendation ? historical ? 'Historical leader' : 'Lead supplier' : 'Eligible';
        const timing = row.timing === 'before' ? 'Before projected shortfall' : row.timing === 'at-or-after' ? 'At or after projected shortfall' : null;
        const metricRows = [
          { key: 'delivery', label: 'Delivery speed', value: metrics.delivery === null ? 'Not recorded' : `${number.format(candidate.leadDays)} days`, basis: 'Case record · faster scores higher; 28 days or more scores zero.' },
          { key: 'stock', label: 'Available stock', value: Number.isFinite(candidate.availableUnits) && candidate.availableUnits >= 0 ? `${number.format(candidate.availableUnits)} units` : 'Not recorded', basis: stockTarget === null ? 'Seven-day demand target unavailable.' : `Case record · full credit at ${number.format(stockTarget)} units (seven days of case demand).` },
          { key: 'cost', label: 'Unit cost vs usual', value: metrics.cost === null || priceIndex === null ? 'Not available' : `${number.format(priceIndex)}% of usual`, basis: recordedPrice && candidate.quote
            ? `Case quote · ${candidate.quote.offeredUnitPrice.toFixed(2)} ${candidate.quote.currency}/unit vs ${candidate.quote.usualUnitPrice.toFixed(2)} usual.`
            : priceIndex !== null ? 'Scenario assumption · not a supplier quote.' : 'No usable price evidence or scenario assumption.' },
          { key: 'reliability', label: 'On-time delivery', value: metrics.reliability === null ? 'Not available' : `${metrics.reliability}% on time`, basis: metrics.reliability === null ? 'No supplier performance recorded.' : 'Scenario assumption · not measured supplier performance.' },
        ] as const;
        const isLeader = row === recommendation;
        return <details key={candidate.id} className={`supplier-score${isLeader ? ' supplier-score--leader' : ''}`}>
          <summary aria-label={`Supplier score for ${supplier}${isLeader ? `, ${historical ? 'historical leader' : 'lead supplier'}` : ''}: ${score === null ? 'not scored' : `${score.toFixed(1)} out of 100`}`}>
            <span><strong>{supplier}</strong><small>{status}{timing && candidate.eligible && ` · ${timing}`}</small></span>
            <span className="supplier-score-value">{score === null ? 'Not scored' : `${score.toFixed(1)}/100`} <span aria-hidden="true">⌄</span></span>
          </summary>
          <div className="supplier-score-detail">
            <p>{candidate.productCode} · {candidate.strength} · {candidate.formulation} · {candidate.route}</p>
            <p className="muted">{candidate.reason}{Number.isFinite(observed.getTime()) && ` · Stock observation: ${timestamp.format(observed)}`}</p>
            {daysUntilStockout !== null && <p className="muted">Projected time to shortfall at assessment: {number.format(daysUntilStockout)} days.</p>}
            <dl>{metricRows.map(({ key, label, value, basis }) => {
              const points = metrics[key];
              return <div key={key}>
                <dt>{label} <small>{supplierWeights[key]}% weight</small></dt>
                <dd><strong>{value}</strong><span>{points === null ? 'No score' : `${number.format(points * supplierWeights[key] / 100)}/${supplierWeights[key]} points`}</span><small>{basis}</small></dd>
              </div>;
            })}</dl>
            <p className="muted">Cost scores measure the premium or discount against each supplier’s usual price, not the cheapest absolute quote. Up to 90% of usual earns full cost points; 150% or more earns none.</p>
          </div>
        </details>;
      })}
    </div>
  </div>;
}
