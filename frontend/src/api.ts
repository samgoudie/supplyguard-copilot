import type { ChatAnswer, ChatConfiguration, ChatTurn, ResearchAnswer, SupplyCase, Workspace, ScenarioConfiguration, ScenarioParameters, ScenarioRun, ScenarioResult, NewsBriefing, NewsConfiguration } from './contracts';

export class RequestError extends Error {
  readonly status: number;

  constructor(message: string, status: number) {
    super(message);
    this.status = status;
  }
}

async function request<T>(path: string, body?: object, signal?: AbortSignal): Promise<T> {
  const response = await fetch(path, {
    method: body ? 'POST' : 'GET',
    credentials: 'same-origin',
    headers: body ? { 'Content-Type': 'application/json', 'X-SupplyGuard-Request': '1' } : {},
    body: body ? JSON.stringify(body) : undefined,
    signal,
  });
  if (!response.ok) {
    if (response.status === 401) throw new Error('Sign-in required. Use Sign in with Microsoft to authenticate.');
    if (response.status === 403) throw new Error('Access denied. This account is not an authorised SupplyGuard reviewer.');
    const payload: unknown = await response.json().catch(() => null);
    const detail = payload && typeof payload === 'object'
      ? ('detail' in payload ? payload.detail : 'error' in payload ? payload.error : undefined)
      : undefined;
    throw new RequestError(typeof detail === 'string' ? detail : `Request failed (${response.status}). No action is confirmed.`, response.status);
  }
  return response.json() as Promise<T>;
}

export const getWorkspace = (historical = false) => request<Workspace>(historical ? '/api/workspace/history' : '/api/workspace');
export const getNewsConfiguration = (signal?: AbortSignal) => request<NewsConfiguration>('/api/news/configuration', undefined, signal);
export const createNewsBriefing = (input: { topic: string; days: number }, signal?: AbortSignal) =>
  request<NewsBriefing>('/api/news/briefings', input, signal);
export const getScenarioConfiguration = (signal?: AbortSignal) => request<ScenarioConfiguration>('/api/scenario-runs/configuration', undefined, signal);
export const getScenarioRuns = (signal?: AbortSignal) => request<ScenarioRun[]>('/api/scenario-runs', undefined, signal);
export const startScenarioRun = (parameters: ScenarioParameters) => request<ScenarioRun>('/api/scenario-runs', parameters);
export const cancelScenarioRun = (id: string) => request<{ status: string }>(`/api/scenario-runs/${encodeURIComponent(id)}/cancel`, {});
export const getScenarioResult = (id: string, signal?: AbortSignal) => request<ScenarioResult>(`/api/scenario-runs/${encodeURIComponent(id)}/result`, undefined, signal);
export const getChatConfiguration = (signal?: AbortSignal) => request<ChatConfiguration>('/api/chat', undefined, signal);
export const researchMedicine = (medicineId: string, signal: AbortSignal) =>
  request<ResearchAnswer>(`/api/research?medicineId=${encodeURIComponent(medicineId)}`, undefined, signal);
export const askSupplyChat = (messages: ChatTurn[], medicineId: string | null, signal: AbortSignal) =>
  request<ChatAnswer>('/api/chat', { messages, medicineId }, signal);
export const createCase = (scenario: string, medicineId?: string, datasetReleaseId?: string | null) =>
  request<SupplyCase>('/api/cases', { scenario, medicineId, datasetReleaseId });
export const investigate = (item: SupplyCase) =>
  request<{ id: string }>(`/api/cases/${encodeURIComponent(item.id)}/investigate`, { version: item.version });
export const decide = (item: SupplyCase, decision: 'approve' | 'reject', note: string) =>
  request<SupplyCase>(`/api/cases/${encodeURIComponent(item.id)}/decision`,
    { version: item.version, proposalHash: item.proposal?.hash, decision, note });
export const reopenReview = (item: SupplyCase) =>
  request<SupplyCase>(`/api/cases/${encodeURIComponent(item.id)}/reopen-review`, { version: item.version });
export const invalidate = (item: SupplyCase, datasetReleaseId?: string | null) =>
  request<SupplyCase>(`/api/cases/${encodeURIComponent(item.id)}/invalidate`, { version: item.version, datasetReleaseId });
export const execute = (item: SupplyCase) =>
  request<SupplyCase>(`/api/cases/${encodeURIComponent(item.id)}/execute`,
    { version: item.version, proposalHash: item.proposal?.hash });
