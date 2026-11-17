import type { Workspace } from './contracts';

const date = (value: string) => new Date(value).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' });

export default function DataProvenance({ source, lastKnown }: { source: Workspace['dataSource']; lastKnown: boolean }) {
  return <aside className={`data-provenance${lastKnown ? ' data-provenance--last-known' : ''}`} aria-label="Dataset provenance">
    <div><strong>{lastKnown ? 'Last verified source: ' : ''}{source?.label ?? 'Source status unavailable'}</strong>
      {source?.observedAt && <span>{source.sourceKind === 'fabric-scenario' ? 'Synthetic snapshot' : 'Observed'} {date(source.observedAt)}</span>}
      {source?.publishedAt && <span>Published {date(source.publishedAt)}</span>}
    </div>
    <details><summary>Source and safeguards</summary>
      <p>{source?.detail ?? 'Source connectivity has not been confirmed.'}</p>
      {source?.releaseId && <p>Dataset <code>{source.releaseId}</code></p>}
      {source?.sha256 && <p>SHA-256 <code>{source.sha256}</code></p>}
      <p>Operational warnings are not clinical severity. Staff review is required; no orders or messages are sent.</p>
    </details>
  </aside>;
}
