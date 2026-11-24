import { useEffect, useRef, useState } from 'react';
import { createNewsBriefing, getNewsConfiguration, RequestError } from './api';
import type { NewsBriefing, NewsConfiguration } from './contracts';
import './news.css';

const date = (value: string) => new Date(value).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric' });
const time = (value: string) => new Date(value).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' });
const describe = (error: unknown) => error instanceof Error ? error.message : 'News retrieval could not be confirmed.';

export type NewsState = {
  briefing: NewsBriefing | null;
  configuration: NewsConfiguration | null;
  busy: boolean;
  error: string | null;
};

export default function NewsPage({ active, autoLoad, onNewsState }: {
  active: boolean;
  autoLoad: boolean;
  onNewsState: (state: NewsState) => void;
}) {
  const [configuration, setConfiguration] = useState<NewsConfiguration | null>(null);
  const [connectionError, setConnectionError] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [trackingError, setTrackingError] = useState(false);
  const [topic, setTopic] = useState('all');
  const [days, setDays] = useState(7);
  const [filter, setFilter] = useState('');
  const [briefing, setBriefing] = useState<NewsBriefing | null>(null);
  const [busy, setBusy] = useState(false);
  const [refreshFailed, setRefreshFailed] = useState(false);
  const mounted = useRef(true);
  const controller = useRef<AbortController | null>(null);
  const feed = useRef<HTMLDivElement | null>(null);
  const attempted = useRef(false);

  useEffect(() => { mounted.current = true; return () => { mounted.current = false; controller.current?.abort(); }; }, []);
  useEffect(() => { feed.current?.scrollTo({ top: 0 }); }, [briefing]);
  useEffect(() => {
    if (!active && !autoLoad) return;
    const abort = new AbortController();
    void getNewsConfiguration(abort.signal).then(value => {
      if (!abort.signal.aborted) { setConfiguration(value); setConnectionError(null); }
    }).catch(reason => { if (!abort.signal.aborted) setConnectionError(describe(reason)); });
    return () => abort.abort();
  }, [active, autoLoad]);
  useEffect(() => {
    if ((active || autoLoad) && configuration?.available && !briefing && !attempted.current && !controller.current) {
      void load(true);
    }
  });
  useEffect(() => {
    onNewsState({ briefing, configuration, busy, error: connectionError ?? error });
  }, [briefing, configuration, busy, connectionError, error, onNewsState]);

  async function load(automatic = false) {
    if (busy || !configuration?.available || controller.current) return;
    attempted.current = true;
    const abort = new AbortController();
    controller.current = abort;
    const timeout = setTimeout(() => abort.abort(), 75000);
    setBusy(true); setError(null); setRefreshFailed(false); setTrackingError(false);
    try {
      for (let attempt = 0; ; attempt++) {
        try {
          const result = await createNewsBriefing({ topic, days }, abort.signal);
          if (mounted.current) { setBriefing(result); setError(null); }
          break;
        } catch (reason) {
          if (!automatic || attempt >= 2 || abort.signal.aborted ||
              !(reason instanceof RequestError) || ![429, 503].includes(reason.status)) throw reason;
          if (mounted.current) setError(`${describe(reason)} Retrying automatically.`);
          await new Promise<void>((resolve, reject) => {
            const timer = setTimeout(() => { abort.signal.removeEventListener('abort', stopped); resolve(); }, reason.status === 429 ? 15000 : (attempt + 1) * 5000);
            function stopped() { clearTimeout(timer); reject(new DOMException('Request stopped', 'AbortError')); }
            abort.signal.addEventListener('abort', stopped, { once: true });
          });
        }
      }
    } catch (reason) {
      if (mounted.current) {
        setError(abort.signal.aborted ? 'News request stopped or timed out. No new briefing is confirmed.' : describe(reason));
        setRefreshFailed(true);
      }
    } finally {
      clearTimeout(timeout);
      controller.current = null;
      if (mounted.current) setBusy(false);
    }
  }
  function recordClick(url: string | null) {
    if (!url) return;
    void fetch(url, { method: 'GET', mode: 'no-cors', credentials: 'omit', keepalive: true, referrerPolicy: 'no-referrer' })
      .catch(() => { if (mounted.current) setTrackingError(true); });
  }
  const label = (id: string) => configuration?.topics.find(x => x.id === id)?.label ?? id;
  const needle = filter.trim().toLocaleLowerCase('en-GB');
  const visible = briefing?.items.filter(item =>
    `${item.heading} ${item.summary} ${item.source.publisher}`.toLocaleLowerCase('en-GB').includes(needle)) ?? [];
  return <div className="news-page">
    <section className="panel news-controls" aria-label="News search and filters">
      <div className="news-toolbar">
        <label className="news-filter" htmlFor="news-filter">Filter this briefing
          <input id="news-filter" type="search" placeholder="Headlines or publishers" value={filter}
            onChange={event => setFilter(event.target.value)} />
        </label>
        <form aria-label="Get a news briefing" onSubmit={event => { event.preventDefault(); void load(); }}>
        <label htmlFor="news-topic">Supply-chain topic<select id="news-topic" value={topic} disabled={busy} onChange={event => setTopic(event.target.value)}>
          {(configuration?.topics ?? [{ id: 'all', label: 'All supply signals' }]).map(item => <option key={item.id} value={item.id}>{item.label}</option>)}
        </select></label>
        <label htmlFor="news-days">Source updated within<select id="news-days" value={days} disabled={busy} onChange={event => setDays(Number(event.target.value))}>
          <option value={1}>24 hours</option><option value={7}>7 days</option><option value={30}>30 days</option>
        </select></label>
        <button className="button primary" disabled={busy || !configuration?.available} type="submit">{busy ? 'Preparing briefing…' : briefing ? 'Refresh briefing' : 'Get latest briefing'}</button>
        {busy && <button className="button secondary" type="button" onClick={() => controller.current?.abort()}>Stop</button>}
        </form>
      </div>
      <p className="news-cost-note">The briefing loads automatically using metered retrieval. Filtering stays in this browser; it does not make another search.</p>
      {connectionError && <p className="error" role="alert">{connectionError}</p>}
      {configuration && !configuration.available && <p className="news-connection" role="status">News retrieval is not connected yet. No example stories or fallback feed are presented as live news.</p>}
      {error && <p className="error" role="alert">{error}{briefing && ` Showing the previous briefing from ${time(briefing.retrievedAt)}.`}</p>}
      {trackingError && <p className="news-connection" role="status">The source link was opened, but its click-recording request could not be confirmed.</p>}
      {busy && <p role="status" aria-live="polite">Retrieving public sources and preparing a cited summary. No stock, case or private chat data is sent.</p>}
    </section>
    <section className="panel news-results" aria-labelledby="news-results-title">
      <div className="news-results-heading"><div>
        <h2 id="news-results-title">{briefing ? label(briefing.topic) : 'Recent supply-chain reports'}</h2>
        {briefing && <p>{refreshFailed ? 'Previous briefing — refresh failed. ' : busy ? 'Previous briefing — updating. ' : ''}
          Retrieved {time(briefing.retrievedAt)} · source-update window: {briefing.days === 1 ? '24 hours' : `${briefing.days} days`}</p>}
      </div>
        {briefing && <span className="news-item-count">{needle ? `${visible.length} of ` : ''}{briefing.items.length} cited {briefing.items.length === 1 ? 'report' : 'reports'}</span>}
      </div>
      <div className="news-scroll" ref={feed} tabIndex={0} role="region" aria-label="Scrollable news reports" aria-busy={busy}>
        {!briefing ? <div className="news-empty"><h3>{busy ? 'Preparing your briefing' : 'Your news briefing will appear here'}</h3>
          <p>The latest public reports load automatically. Choose a topic and update window above to request a different briefing.</p></div>
          : briefing.items.length === 0 ? <div className="news-empty"><h3>No reliably dated reports returned</h3>
            <p>This does not establish that no disruption exists.</p></div>
          : visible.length === 0 ? <div className="news-empty"><h3>No reports match this filter</h3>
            <button type="button" className="button secondary" onClick={() => setFilter('')}>Clear filter</button></div>
          : <ol className="news-list">{visible.map(item => <li key={item.source.url}><article className="news-card">
            <NewsPicture key={item.source.thumbnailUrl ?? 'no-image'} url={item.source.thumbnailUrl} />
            <div className="news-copy">
              <div className="news-card-meta"><span>{label(item.topic)}</span><span>AI briefing</span></div>
              <h3><a href={item.source.navigationUrl} target="_blank" rel="noopener noreferrer" referrerPolicy="no-referrer"
                onClick={() => recordClick(item.source.clickPingUrl)}>{item.heading}</a></h3>
              <p className="news-summary">{item.summary}</p>
              <details className="news-context"><summary>Potential supply-chain relevance</summary><p>{item.relevance}</p></details>
              <footer><a href={item.source.navigationUrl} target="_blank" rel="noopener noreferrer" referrerPolicy="no-referrer"
                onClick={() => recordClick(item.source.clickPingUrl)}>Read original at {item.source.publisher}</a>
                <span>Source updated <time dateTime={item.source.updatedAt}>{date(item.source.updatedAt)}</time></span>
              </footer>
            </div>
          </article></li>)}</ol>}
      </div>
    </section>
    <details className="news-quality-note"><summary>Source dates, images and briefing limitations</summary>
      <p>{briefing?.notice ?? 'Public news and AI-generated summaries are informational, not confirmed shortages or clinical advice. Source update dates are not guaranteed publication dates.'}
        {briefing && briefing.undatedExcluded > 0 && ` ${briefing.undatedExcluded} undated matches excluded; crawl time is not publication time.`}
        {briefing && briefing.olderExcluded > 0 && ` ${briefing.olderExcluded} older matches excluded.`}
        {briefing && briefing.otherExcluded > 0 && ` ${briefing.otherExcluded} other unsuitable/future-dated matches excluded.`}</p>
      <p>Images are the matching thumbnails supplied for cited articles, loaded directly from their source/CDN. Missing or unavailable images are labelled; no stock photos are substituted. English-language coverage uses UK search ranking.</p>
      <p>{configuration?.available ? 'Briefings use metered public-news retrieval and AI. No private stock, case or chat data is sent.' : configuration?.notice ?? 'Checking the protected news connection…'}</p>
    </details>
  </div>;
}

function NewsPicture({ url }: { url: string | null }) {
  const [failed, setFailed] = useState(false);
  return <div className="news-picture" aria-hidden="true">
    {url && !failed ? <img src={url} alt="" width={180} height={120} loading="lazy" decoding="async"
      referrerPolicy="no-referrer" onError={() => setFailed(true)} />
      : <div className="news-picture-empty"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7"><rect x="3" y="4" width="18" height="16" rx="2" /><circle cx="8" cy="9" r="1.5" /><path d="m3 17 5-5 4 4 3-3 6 6" /></svg>
        <span>{failed ? 'Image unavailable' : 'No source image'}</span></div>}
  </div>;
}
