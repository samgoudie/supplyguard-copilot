import { useEffect, useId, useRef, useState } from 'react';
import { researchMedicine } from './api';
import type { MedicineAvailability, ResearchAnswer } from './contracts';

export default function SupplyResearch({ medicines, selectedMedicineId, blocked = false, onSearchStarted }: {
  medicines: MedicineAvailability[]; selectedMedicineId: string | null; blocked?: boolean; onSearchStarted?: () => void;
}) {
  const id = useId();
  const [choice, setChoice] = useState<string | null>(null);
  const [answer, setAnswer] = useState<ResearchAnswer | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const controller = useRef<AbortController | null>(null);
  const mounted = useRef(true);
  const medicineId = choice ?? selectedMedicineId ?? medicines[0]?.id ?? '';
  const medicine = medicines.find(item => item.id === medicineId);
  useEffect(() => { mounted.current = true; return () => { mounted.current = false; controller.current?.abort(); }; }, []);

  async function search() {
    if (blocked || !medicine || controller.current) return;
    const active = new AbortController();
    controller.current = active;
    onSearchStarted?.();
    setChoice(medicineId); setBusy(true); setError(null); setAnswer(null);
    try {
      const result = await researchMedicine(medicineId, active.signal);
      if (mounted.current && !active.signal.aborted) setAnswer(result);
    } catch (reason: unknown) {
      if (mounted.current) setError(active.signal.aborted ? 'Search stopped. No results were received.'
        : reason instanceof Error ? reason.message : 'Official regulator search failed. No results were received.');
    } finally {
      controller.current = null;
      if (mounted.current) setBusy(false);
    }
  }
  return <div className="chat-scroll research-panel">
    <h3>Research official medicine alerts</h3>
    <p>Search the Medicines and Healthcare products Regulatory Agency (MHRA) on GOV.UK.
      These are publisher search matches, not confirmation of a shortage, matching batch or equivalent formulation.</p>
    {blocked && <p className="chat-notice" role="status">Research is paused while workspace data is historical or unverified. Check current data before searching.</p>}
    <form onSubmit={event => { event.preventDefault(); void search(); }}>
      <label htmlFor={`${id}-medicine`}>Medicine to research</label>
      <select id={`${id}-medicine`} value={medicineId} disabled={blocked || busy || medicines.length === 0}
        onChange={event => { setChoice(event.target.value); setAnswer(null); setError(null); }}>
        {medicines.length === 0 && <option value="">Current catalogue unavailable</option>}
        {medicines.map(item => <option key={item.id} value={item.id}>{item.product.name}</option>)}
      </select>
      <button className="button primary" type="submit" disabled={blocked || busy || !medicine}>Search official alerts</button>
      {busy && <button className="button secondary" type="button" onClick={() => controller.current?.abort()}>Stop search</button>}
    </form>
    <p className="chat-context">Only the selected medicine name is sent to GOV.UK.
      Results cannot change case evidence, approvals or stock. No general web search or AI summary is substituted.</p>
    {busy && <p className="chat-status" role="status">Searching official regulator notices...</p>}
    {error && <p className="chat-error" role="alert">{error}</p>}
    {answer && <section aria-label={`Research results for ${answer.query}`}>
      <h3>Results for {answer.query}</h3>
      <p className="chat-status" role="status">{answer.totalMatches === 0 ? 'No matching official alerts were found. This does not establish that no supply issue exists.'
        : `Showing ${answer.articles.length} of ${answer.totalMatches} publisher search matches.`}</p>
      <p className="chat-status">Retrieved from {answer.publisher}: {new Date(answer.retrievedAt).toLocaleString('en-GB')}.</p>
      {answer.articles.map(article => <article className="chat-message chat-answer" key={article.url}>
        <h4><a href={article.url} target="_blank" rel="noopener noreferrer">{article.title}</a></h4>
        <p>Published or updated: <time dateTime={article.publishedAt}>{new Date(article.publishedAt).toLocaleString('en-GB')}</time></p>
        <p>{article.summary}</p><small>Publisher's description. Verify medicine, formulation, batch, dates and applicability at the source.</small>
      </article>)}
    </section>}
  </div>;
}
