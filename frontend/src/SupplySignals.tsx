import { useEffect, useState } from 'react';
import type { NewsState } from './NewsPage';
import './supply-signals.css';

export default function SupplySignals({ state, motionPaused, onNews }: {
  state: NewsState;
  motionPaused: boolean;
  onNews: () => void;
}) {
  const [index, setIndex] = useState(0);
  const [paused, setPaused] = useState(false);
  const [interacting, setInteracting] = useState(false);
  const [reducedMotion, setReducedMotion] = useState(() => typeof window !== 'undefined' && window.matchMedia('(prefers-reduced-motion: reduce)').matches);
  const items = state.briefing?.items ?? [];
  const current = items[index % (items.length || 1)];

  useEffect(() => {
    const preference = window.matchMedia('(prefers-reduced-motion: reduce)');
    const change = () => setReducedMotion(preference.matches);
    preference.addEventListener('change', change);
    return () => preference.removeEventListener('change', change);
  }, []);
  useEffect(() => setIndex(0), [state.briefing]);
  useEffect(() => {
    if (items.length < 2 || paused || interacting || motionPaused || reducedMotion) return;
    const timer = window.setInterval(() => setIndex(value => (value + 1) % items.length), 8000);
    return () => window.clearInterval(timer);
  }, [items.length, paused, interacting, motionPaused, reducedMotion]);

  function move(direction: number) {
    setPaused(true);
    setIndex(value => (value + direction + items.length) % items.length);
  }
  const topic = current && (state.configuration?.topics.find(item => item.id === current.topic)?.label ?? current.topic);
  return <section className="supply-signals" aria-labelledby="supply-signals-title"
    onMouseEnter={() => setInteracting(true)} onMouseLeave={() => setInteracting(false)}
    onFocus={() => setInteracting(true)} onBlur={event => {
      if (!event.currentTarget.contains(event.relatedTarget)) setInteracting(false);
    }}>
    <div className="supply-signals-header">
      <div><span className="home-eyebrow">The wider picture</span><h2 id="supply-signals-title">Supply signals</h2></div>
      <button type="button" className="home-link" onClick={onNews}>Open news <span aria-hidden="true">→</span></button>
    </div>
    {state.error && <p className="supply-signals-status" role="status">News retrieval could not be confirmed: {state.error}{current && ' Showing the previous briefing.'}</p>}
    {current ? <>
      <div className="supply-signals-story">
        <SignalPicture key={current.source.thumbnailUrl ?? 'no-image'} url={current.source.thumbnailUrl} />
        <div className="supply-signals-copy">
          <div className="supply-signals-meta"><span>{topic}</span><span>AI briefing</span></div>
          <h3><a href={current.source.navigationUrl} target="_blank" rel="noopener noreferrer" referrerPolicy="no-referrer">{current.heading}</a></h3>
          <p>{current.summary}</p>
          <details className="supply-signals-relevance"><summary>Potential supply-chain relevance</summary><p>{current.relevance}</p></details>
          <footer className="supply-signals-source">
            <a href={current.source.navigationUrl} target="_blank" rel="noopener noreferrer" referrerPolicy="no-referrer">Read original at {current.source.publisher}</a>
            <span>Source updated <time dateTime={current.source.updatedAt}>{new Date(current.source.updatedAt).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric' })}</time></span>
          </footer>
        </div>
      </div>
      <div className="supply-signals-bottom">
        <p>Signal {index % items.length + 1} of {items.length} · retrieved {new Date(state.briefing!.retrievedAt).toLocaleString('en-GB', { dateStyle: 'medium', timeStyle: 'short' })} · not a confirmed shortage</p>
        {items.length > 1 && <div className="supply-signals-controls" role="group" aria-label="Supply signal controls">
          <button type="button" onClick={() => move(-1)} aria-label="Previous signal">←</button>
          <button type="button" onClick={() => setPaused(value => !value)} disabled={motionPaused || reducedMotion}
            aria-label={paused ? 'Resume rotating signals' : 'Pause rotating signals'}>{paused || motionPaused || reducedMotion ? 'Play' : 'Pause'}</button>
          <button type="button" onClick={() => move(1)} aria-label="Next signal">→</button>
        </div>}
      </div>
      {(motionPaused || reducedMotion) && items.length > 1 && <p className="supply-signals-status">Rotation paused by motion settings.</p>}
    </> : !state.error && <p className="supply-signals-status" role="status">
      {state.busy || !state.configuration ? 'Preparing the latest news briefing…'
        : !state.configuration.available ? 'News retrieval is not connected.'
          : 'No reliably dated reports were returned.'}
    </p>}
  </section>;
}

function SignalPicture({ url }: { url: string | null }) {
  const [failed, setFailed] = useState(false);
  return <div className="supply-signals-picture" aria-hidden="true">
    {url && !failed ? <img src={url} alt="" width={180} height={120} loading="lazy" decoding="async"
      referrerPolicy="no-referrer" onError={() => setFailed(true)} />
      : <div className="supply-signals-picture-empty"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7"><rect x="3" y="4" width="18" height="16" rx="2" /><circle cx="8" cy="9" r="1.5" /><path d="m3 17 5-5 4 4 3-3 6 6" /></svg>
        <span>{failed ? 'Image unavailable' : 'No source image'}</span></div>}
  </div>;
}
