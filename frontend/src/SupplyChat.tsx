import { useEffect, useId, useRef, useState } from 'react';
import { askSupplyChat, getChatConfiguration } from './api';
import type { ChatAnswer, ChatConfiguration, ChatTurn, MedicineAvailability } from './contracts';
import SupplyResearch from './SupplyResearch';
import './supply-chat.css';

interface Exchange {
  question: string;
  result: ChatAnswer;
}

export default function SupplyChat({ medicines, selectedMedicineId }: {
  medicines: MedicineAvailability[];
  selectedMedicineId: string | null;
}) {
  const id = useId();
  const [open, setOpen] = useState(false);
  const [tool, setTool] = useState<'data' | 'research'>('data');
  const [configuration, setConfiguration] = useState<ChatConfiguration | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [draft, setDraft] = useState('');
  const [exchanges, setExchanges] = useState<Exchange[]>([]);
  const [pending, setPending] = useState<string | null>(null);
  const [conversationMedicineId, setConversationMedicineId] = useState<string | null>(null);
  const controller = useRef<AbortController | null>(null);
  const mounted = useRef(true);
  const input = useRef<HTMLTextAreaElement>(null);
  const launcher = useRef<HTMLButtonElement>(null);
  const end = useRef<HTMLDivElement>(null);

  useEffect(() => {
    mounted.current = true;
    const load = new AbortController();
    void getChatConfiguration(load.signal).then(setConfiguration).catch((reason: unknown) => {
      if (!load.signal.aborted) setError(describe(reason));
    });
    return () => {
      mounted.current = false;
      load.abort();
      controller.current?.abort();
    };
  }, []);

  useEffect(() => {
    if (open) end.current?.scrollIntoView({ block: 'nearest' });
  }, [open, exchanges, pending, error]);

  const contextId = exchanges.length ? conversationMedicineId : selectedMedicineId;
  const contextName = medicines.find(item => item.id === contextId)?.product.name ?? 'No medicine selected';
  const full = configuration !== null && exchanges.length * 2 >= configuration.maxMessages;
  const busy = pending !== null;
  const canAsk = configuration?.available === true && !busy && !full;

  useEffect(() => {
    if (open && canAsk) input.current?.focus();
  }, [open, canAsk]);

  function close() {
    setOpen(false);
    launcher.current?.focus();
  }

  function reset() {
    setExchanges([]);
    setConversationMedicineId(null);
    setDraft('');
    setError(null);
    input.current?.focus();
  }

  async function send(question: string) {
    question = question.trim();
    if (!canAsk || !question || !configuration || controller.current) return;
    if (question.length > configuration.maxMessageLength) {
      setError(`Keep your question within ${configuration.maxMessageLength} characters.`);
      return;
    }
    const messages: ChatTurn[] = exchanges.flatMap(exchange => [
      { role: 'user', content: exchange.question },
      { role: 'assistant', content: exchange.result.answer },
    ]);
    messages.push({ role: 'user', content: question });
    const active = new AbortController();
    controller.current = active;
    const timeout = setTimeout(() => active.abort('timeout'), 165000);
    setPending(question);
    setDraft('');
    setError(null);
    try {
      const result = await askSupplyChat(messages, contextId, active.signal);
      if (!mounted.current || active.signal.aborted) return;
      setExchanges(current => [...current, { question, result }]);
      setConversationMedicineId(result.medicineId ?? contextId);
    } catch (reason: unknown) {
      if (!mounted.current) return;
      setError(active.signal.aborted
        ? active.signal.reason === 'timeout' ? 'The chat request timed out. No answer was received.'
          : 'Chat request stopped. No answer was received.'
        : describe(reason));
      setDraft(question);
    } finally {
      clearTimeout(timeout);
      controller.current = null;
      if (mounted.current) setPending(null);
    }
  }

  return <>
    <button ref={launcher} className="button primary chat-launcher" type="button"
      aria-label="Ask SupplyGuard" aria-expanded={open} aria-controls={`${id}-panel`} onClick={() => setOpen(current => !current)}>
      <span aria-hidden="true">?</span><span className="chat-launcher-label">Ask SupplyGuard</span>
    </button>
    {open && <section className="supply-chat" id={`${id}-panel`} role="dialog"
      aria-labelledby={`${id}-title`} onKeyDown={event => {
        if (event.key === 'Escape') { event.stopPropagation(); close(); }
      }}>
      <header className="chat-heading">
        <div><span className="eyebrow">SUPPLY-CHAIN QUESTIONS</span><h2 id={`${id}-title`}>Ask SupplyGuard</h2></div>
        <div><button className="button secondary" type="button" disabled={busy || tool !== 'data'} onClick={reset}>New chat</button>
          <button className="chat-close" type="button" aria-label="Close supply-chain chat" onClick={close}>X</button></div>
      </header>
      <div className="chat-tools" role="group" aria-label="SupplyGuard read-only tools">
        <button type="button" aria-pressed={tool === 'data'} disabled={busy} onClick={() => setTool('data')}>Ask the data</button>
        <button type="button" aria-pressed={tool === 'research'} disabled={busy} onClick={() => setTool('research')}>Research alerts</button>
      </div>
      {tool === 'research' ? <SupplyResearch medicines={medicines} selectedMedicineId={selectedMedicineId} /> : <>
      <div className="chat-notice" role="status">{configuration?.notice ?? 'Checking chat availability...'}</div>
      {configuration?.loginRequired && <a className="chat-notice" href="/auth/login?fabric=true">Sign in to authorise Fabric access</a>}
      <div className="chat-context"><strong>Medicine context: {contextName}</strong>
        <span>Read-only. No orders, case changes, approvals or messages.</span>
        {exchanges.length > 0 && contextId !== selectedMedicineId &&
          <span>Dashboard selection has changed. This chat keeps its context; start a new chat to use the new selection.</span>}
      </div>
      <div className="chat-scroll">
        <div className="chat-prompts" aria-label="Suggested supply-chain questions">
          <p>Try a question{configuration?.mode === 'replay' ? ' (bounded local Replay)' : ''}</p>
          {configuration?.prompts.map(prompt => <button key={prompt.label} type="button"
            disabled={!canAsk || (prompt.requiresMedicine && !contextId)}
            title={prompt.question} onClick={() => void send(prompt.question)}>
            <strong>{prompt.label}</strong><span>{prompt.question}</span>
          </button>)}
        </div>
        <div role="log" aria-label="Supply-chain conversation" aria-live="polite" aria-relevant="additions">
          {exchanges.map((exchange, index) => <div className="chat-exchange" key={index}>
            <div className="chat-message chat-user"><strong>You</strong><p>{exchange.question}</p></div>
            <article className="chat-message chat-answer">
              <strong>SupplyGuard <span>{!exchange.result.supported ? 'Needs clarification'
                : exchange.result.mode === 'fabric' ? 'Fabric data agent' : exchange.result.mode === 'replay' ? 'Local Replay' : 'AI + verified Fabric data'}</span></strong>
              <p>{exchange.result.answer}</p>
              {exchange.result.sources.length > 0 && <details className="chat-sources">
                <summary>{exchange.result.mode === 'fabric' ? 'Fabric connection and dataset context' : 'Sources and synthetic snapshot reference'}</summary>
                <p>Reference: {new Date(exchange.result.dataAsOf).toLocaleString('en-GB')}. Generated synthetic data, not evidence of a recent operational update.</p>
                <ul>{exchange.result.sources.map(source => <li key={source.id}><strong>{source.label}</strong><p>{source.detail}</p></li>)}</ul>
              </details>}
            </article>
          </div>)}
          {pending && <div className="chat-message chat-user"><strong>You</strong><p>{pending}</p></div>}
        </div>
        {busy && <p className="chat-status" role="status">{configuration?.mode === 'fabric' ? 'Asking the read-only Fabric data agent...' : 'Checking the synthetic data...'}</p>}
        {error && <div className="chat-error" role="alert">{error}
          {!configuration && <button className="button secondary" type="button" onClick={() => {
            setError(null);
            void getChatConfiguration().then(setConfiguration).catch((reason: unknown) => setError(describe(reason)));
          }}>Retry connection check</button>}
        </div>}
        {full && <p className="chat-status" role="status">This conversation has reached its limit. Start a new chat to continue.</p>}
        <div ref={end} />
      </div>
      <form className="chat-composer" onSubmit={event => { event.preventDefault(); void send(draft); }}>
        <label htmlFor={`${id}-question`}>Your supply-chain question</label>
        <textarea ref={input} id={`${id}-question`} value={draft} rows={2}
          maxLength={configuration?.maxMessageLength ?? 2000} disabled={!canAsk}
          placeholder={configuration?.available ? 'Ask about stock, deliveries or forecast assumptions...' : 'Chat is unavailable until a data connection is ready.'}
          onChange={event => setDraft(event.target.value)} />
        <div><small>{draft.length}/{configuration?.maxMessageLength ?? 2000} characters. Do not enter patient or personal data.</small>
          {busy ? <button className="button secondary" type="button" onClick={() => controller.current?.abort()}>Stop</button>
            : <button className="button primary" type="submit" disabled={!canAsk || !draft.trim()}>Ask question</button>}
        </div>
      </form>
      </>}
    </section>}
  </>;
}

function describe(reason: unknown): string {
  return reason instanceof Error ? reason.message : 'Chat request failed. No answer was received.';
}
