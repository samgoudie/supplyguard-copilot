import { useEffect, useId, useRef, useState } from 'react';
import type { KeyboardEvent, PointerEvent } from 'react';
import { askSupplyChat, getChatConfiguration } from './api';
import type { ChatAnswer, ChatConfiguration, ChatTurn, MedicineAvailability } from './contracts';
import { clampChatPosition } from './chat-position';
import type { ChatPosition } from './chat-position';
import SupplyResearch from './SupplyResearch';
import './supply-chat.css';
import './supply-chat-theme.css';

interface Exchange {
  question: string;
  result: ChatAnswer;
}

export default function SupplyChat({ medicines, selectedMedicineId, fullPage = false, blocked = false }: {
  medicines: MedicineAvailability[];
  selectedMedicineId: string | null;
  fullPage?: boolean;
  blocked?: boolean;
}) {
  const id = useId();
  const [dialogOpen, setDialogOpen] = useState(false);
  const [previousFullPage, setPreviousFullPage] = useState(fullPage);
  const [tool, setTool] = useState<'data' | 'research'>('data');
  const [configuration, setConfiguration] = useState<ChatConfiguration | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [draft, setDraft] = useState('');
  const [exchanges, setExchanges] = useState<Exchange[]>([]);
  const [pending, setPending] = useState<string | null>(null);
  const [conversationStarted, setConversationStarted] = useState(false);
  const [conversationMedicineId, setConversationMedicineId] = useState<string | null>(null);
  const [position, setPosition] = useState<ChatPosition | null>(null);
  const controller = useRef<AbortController | null>(null);
  const mounted = useRef(true);
  const input = useRef<HTMLTextAreaElement>(null);
  const launcher = useRef<HTMLButtonElement>(null);
  const end = useRef<HTMLDivElement>(null);
  const scrollArea = useRef<HTMLDivElement>(null);
  const panel = useRef<HTMLElement>(null);
  const drag = useRef<{ pointerId: number; x: number; y: number; left: number; top: number; width: number; height: number; moved: boolean } | null>(null);

  if (previousFullPage !== fullPage) {
    setPreviousFullPage(fullPage);
    if (!fullPage) setDialogOpen(conversationStarted);
  }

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

  const open = fullPage || dialogOpen;

  useEffect(() => {
    if (!open || fullPage) return;
    const keepOnScreen = () => {
      const rect = panel.current?.getBoundingClientRect();
      if (rect) setPosition(current => current && clampChatPosition(current, rect, { width: window.innerWidth, height: window.innerHeight }));
    };
    window.addEventListener('resize', keepOnScreen);
    keepOnScreen();
    return () => window.removeEventListener('resize', keepOnScreen);
  }, [open, fullPage]);

  useEffect(() => {
    if (!open) return;
    if (fullPage) {
      if ((exchanges.length || pending || error) && scrollArea.current) scrollArea.current.scrollTop = scrollArea.current.scrollHeight;
    } else {
      end.current?.scrollIntoView({ block: 'nearest' });
    }
  }, [open, fullPage, exchanges, pending, error]);

  const contextId = exchanges.length ? conversationMedicineId : selectedMedicineId;
  const full = configuration !== null && exchanges.length * 2 >= configuration.maxMessages;
  const busy = pending !== null;
  const canAsk = configuration?.available === true && !busy && !full && !blocked;

  useEffect(() => {
    if (open && canAsk && !fullPage) input.current?.focus();
  }, [open, canAsk, fullPage]);

  function close() {
    drag.current = null;
    setDialogOpen(false);
    launcher.current?.focus();
  }

  function startDrag(event: PointerEvent<HTMLDivElement>) {
    if (!event.isPrimary || event.button !== 0 || !panel.current) return;
    const rect = panel.current.getBoundingClientRect();
    drag.current = { pointerId: event.pointerId, x: event.clientX, y: event.clientY,
      left: rect.left, top: rect.top, width: rect.width, height: rect.height, moved: false };
    event.currentTarget.setPointerCapture(event.pointerId);
  }

  function dragPanel(event: PointerEvent<HTMLDivElement>) {
    const start = drag.current;
    if (!start || start.pointerId !== event.pointerId) return;
    const dx = event.clientX - start.x;
    const dy = event.clientY - start.y;
    if (!start.moved && Math.hypot(dx, dy) < 4) return;
    start.moved = true;
    setPosition(clampChatPosition({ x: start.left + dx, y: start.top + dy }, start,
      { width: window.innerWidth, height: window.innerHeight }));
  }

  function movePanel(x: number, y: number) {
    const rect = panel.current?.getBoundingClientRect();
    if (!rect) return;
    setPosition(clampChatPosition({ x: rect.left + x, y: rect.top + y }, rect,
      { width: window.innerWidth, height: window.innerHeight }));
  }

  function moveWithKeyboard(event: KeyboardEvent<HTMLDivElement>) {
    switch (event.key) {
      case 'ArrowLeft': movePanel(-80, 0); break;
      case 'ArrowUp': movePanel(0, -80); break;
      case 'ArrowDown': movePanel(0, 80); break;
      case 'ArrowRight': movePanel(80, 0); break;
      default: return;
    }
    event.preventDefault();
  }

  function reset() {
    setExchanges([]);
    setConversationStarted(false);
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
    setConversationStarted(true);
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
    {!fullPage && <button ref={launcher} className="button primary chat-launcher" type="button"
      aria-label="Ask SupplyGuard" aria-expanded={open} aria-controls={`${id}-panel`} onClick={() => setDialogOpen(current => !current)}>
      <span aria-hidden="true">?</span><span className="chat-launcher-label">Ask SupplyGuard</span>
    </button>}
    {open && <section ref={panel} className={`supply-chat${fullPage ? ' supply-chat--page' : ''}`} id={`${id}-panel`} role={fullPage ? undefined : 'dialog'}
      style={!fullPage && position ? { left: position.x, top: position.y, right: 'auto', bottom: 'auto' } : undefined}
      aria-labelledby={`${id}-title`} onKeyDown={!fullPage ? event => {
        if (event.key === 'Escape') { event.stopPropagation(); close(); }
      } : undefined}>
      <header className="chat-heading">
        <div className={!fullPage ? 'chat-drag-handle' : undefined} title={!fullPage ? 'Drag or use arrow keys to move chat' : undefined}
          role={!fullPage ? 'group' : undefined} tabIndex={!fullPage ? 0 : undefined}
          aria-label={!fullPage ? 'Drag or use arrow keys to move chat' : undefined}
          onKeyDown={!fullPage ? moveWithKeyboard : undefined}
          onPointerDown={!fullPage ? startDrag : undefined} onPointerMove={!fullPage ? dragPanel : undefined}
          onPointerUp={!fullPage ? () => { drag.current = null; } : undefined}
          onPointerCancel={!fullPage ? () => { drag.current = null; } : undefined}
          onLostPointerCapture={!fullPage ? () => { drag.current = null; } : undefined}>
          <h2 id={`${id}-title`}>{fullPage ? 'Conversation' : 'Ask SupplyGuard'}</h2></div>
        <div><button className="button secondary" type="button" disabled={busy || tool !== 'data'} onClick={reset}>New chat</button>
          {!fullPage && <button className="chat-close" type="button" aria-label="Close supply-chain chat" onClick={close}>X</button>}</div>
      </header>
      <div className="chat-tools" role="group" aria-label="SupplyGuard read-only tools">
        <button type="button" aria-pressed={tool === 'data'} disabled={busy} onClick={() => setTool('data')}>Ask the data</button>
        <button type="button" aria-pressed={tool === 'research'} disabled={busy} onClick={() => setTool('research')}>Research alerts</button>
      </div>
      {tool === 'research' ? <SupplyResearch medicines={medicines} selectedMedicineId={selectedMedicineId} blocked={blocked}
        onSearchStarted={() => setConversationStarted(true)} /> : <>
      {blocked ? <div className="chat-notice" role="status">Chat is paused while workspace data is historical or unverified. Check current data before asking.</div>
        : !configuration?.available && <div className="chat-notice" role="status">{configuration?.notice ?? 'Checking chat availability...'}</div>}
      {configuration?.loginRequired && <a className="chat-notice" href="/auth/login?fabric=true">Sign in to authorise Fabric access</a>}
      <div className="chat-scroll" ref={scrollArea}>
        {exchanges.length > 0 && contextId !== selectedMedicineId &&
          <p className="chat-notice" role="status">Dashboard selection has changed. This chat keeps its context; start a new chat to use the new selection.</p>}
        {(!fullPage || (!exchanges.length && !pending)) && <div className="chat-prompts" aria-label="Suggested supply-chain questions">
          <p>Try a question{configuration?.mode === 'replay' ? ' (bounded local Replay)' : ''}</p>
          {configuration?.prompts.map(prompt => <button key={prompt.label} type="button"
            disabled={!canAsk || (prompt.requiresMedicine && !contextId)}
            title={prompt.question} onClick={() => void send(prompt.question)}>
            <strong>{prompt.label}</strong><span>{prompt.question}</span>
          </button>)}
        </div>}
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
        <textarea ref={input} id={`${id}-question`} aria-label="Your supply-chain question" value={draft} rows={2}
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
