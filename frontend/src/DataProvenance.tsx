import type { Workspace } from './contracts';

const date = (value: string) => new Date(value).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' });

export default function DataProvenance({ source, lastKnown }: { source: Workspace['dataSource']; lastKnown: boolean }) {
  return <aside className={`data-provenance${lastKnown ? ' data-provenance--last-known' : ''}`} aria-label="Dataset provenance">
    <span className="source-indicator" aria-hidden="true" />
    <strong>{lastKnown ? 'Last verified snapshot' : source?.sourceKind === 'fabric-scenario' || source?.sourceKind === 'application-scenario' ? 'Synthetic snapshot' : source?.label ?? 'Source status unavailable'}</strong>
    <span>{source?.observedAt ? date(source.observedAt) : 'Observation date unavailable'}</span>
    <details><summary>Details</summary>
      <p><strong>{source?.label ?? 'Source status unavailable'}</strong></p>
      {source?.publishedAt && <p>Published {date(source.publishedAt)}</p>}
      <p>{source?.detail ?? 'Source connectivity has not been confirmed.'}</p>
      {source?.releaseId && <p>Dataset <code>{source.releaseId}</code></p>}
      {source?.sha256 && <p>SHA-256 <code>{source.sha256}</code></p>}
      <p>Demonstration only: generated data is not current medicine availability or clinical guidance. Staff review is required; no orders or messages are sent.</p>
    </details>
  </aside>;
}
