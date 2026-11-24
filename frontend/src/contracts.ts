export interface SupplyCase {
  id: string;
  title: string;
  product: { code: string; name: string; strength: string; formulation: string; route: string };
  scenario: string;
  status: string;
  version: number;
  createdAt: string;
  updatedAt: string;
  stock: { onHand: number; dailyDemand: number; daysCover: number; observedAt: string };
  specialists: {
    name: string; status: string; summary: string | null; executionMode?: string; model?: string | null;
    toolsUsed?: string[] | null;
    metrics?: { inputTokens: number; outputTokens: number; durationMs: number; modelCalls: number; toolCalls: number } | null;
  }[];
  forecast: { daysUntilStockout: number | null; risk: string; method: string } | null;
  criticality: { score: number; level: string; factors: string[] } | null;
  candidates: { id: string; supplier: string; productCode: string; strength: string; formulation: string; route: string; availableUnits: number; leadDays: number; observedAt: string; eligible: boolean; reason: string; quote?: { currency: string; usualUnitPrice: number; offeredUnitPrice: number } }[];
  allocation: { region: string; demand: number; allocated: number }[];
  communication: { english: string; norwegian: string } | null;
  proposal: { version: number; hash: string; expiresAt: string | null; summary: string } | null;
  approval: { status: string; by: string | null; at: string | null; note: string | null; requiresReassessment?: boolean } | null;
  receipt: { id: string; at: string; simulated: boolean } | null;
  evidence: { id: string; label: string; source: string; hash: string; at: string }[];
  activity: { at: string; specialist: string; kind: string; message: string }[];
  metrics: { inputTokens: number; outputTokens: number; durationMs: number; modelCalls: number; toolCalls: number };
  error: string | null;
}

export interface MedicineAvailability {
  id: string;
  product: SupplyCase['product'];
  stock: SupplyCase['stock'];
  outlook: {
    method: string;
    asOf: string;
    history: { weekEnding: string; demand: number; receivedUnits: number; supplierLeadDays: number }[];
    forecast: { week: number; weekEnding: string; demand: number; demandLow: number; demandHigh: number; plannedReceipts: number; netStock: number; stockLow: number; stockHigh: number }[];
    backtests: { horizonWeeks: number; origins: number; modelWape: number; baselineWape: number }[];
    weeklyTrend: number;
    limitations: string;
  };
  planning?: {
    signals: { id: string; kind: string; summary: string; knownAt: string; effectiveFrom: string; effectiveUntil: string; receiptFactor: number; demandMultiplier: number }[];
    receipts: { id: string; expectedAt: string; units: number; status: 'confirmed' | 'assumed'; knownAt: string }[];
    mitigationLeadDays: number;
    mitigationLeadTimeBasis: string;
  } | null;
}

export interface Workspace {
  user: { name: string; email: string };
  runtime: { profile: string; model: string; deployment: string; modelVersion: string; geography: string; workflow: string };
  cases: SupplyCase[];
  medicines: MedicineAvailability[];
  scenarios: { id: string; name: string; description: string }[];
  readiness: { name: string; status: string; detail: string }[];
  readOnly?: boolean;
  dataSource?: {
    provider: string; sourceKind: string; label: string; releaseId: string | null; sha256: string | null;
    observedAt: string | null; publishedAt: string | null; health: string; detail: string;
  };
}

export interface ChatTurn {
  role: 'user' | 'assistant';
  content: string;
}

export interface ChatConfiguration {
  available: boolean;
  mode: 'replay' | 'azureOpenAi' | 'fabric' | 'notConnected';
  notice: string;
  loginRequired?: boolean;
  maxMessages: number;
  maxMessageLength: number;
  prompts: { label: string; question: string; requiresMedicine: boolean }[];
}

export interface ChatAnswer {
  mode: 'replay' | 'azureOpenAi' | 'fabric';
  supported: boolean;
  answer: string;
  medicineId: string | null;
  dataAsOf: string;
  sources: { id: string; label: string; detail: string; asOf: string }[];
}

export interface ResearchAnswer {
  query: string;
  publisher: string;
  retrievedAt: string;
  totalMatches: number;
  articles: { title: string; summary: string; url: string; publishedAt: string }[];
}

export interface ScenarioParameters {
  runId: string; name: string; preset: 'pandemic' | 'cyber-outage'; medicineIds: string[];
  baselineReleaseId: string; baselineSha256: string; startDay: number; durationDays: number;
  demandIncreasePercent: number; receiptReductionPercent: number; recovery: 'lost' | 'catch-up';
  computeConsent: boolean;
}
export interface NewsConfiguration {
  available: boolean;
  notice: string;
  topics: { id: string; label: string }[];
}
export interface NewsBriefing {
  retrievedAt: string;
  topic: string;
  days: number;
  items: {
    id: string;
    heading: string;
    summary: string;
    relevance: string;
    topic: string;
    source: { publisher: string; url: string; navigationUrl: string; clickPingUrl: string | null; updatedAt: string; thumbnailUrl: string | null };
  }[];
  undatedExcluded: number;
  olderExcluded: number;
  otherExcluded: number;
  notice: string;
}

export interface ScenarioConfiguration {
  available: boolean; historyAvailable: boolean; notice: string; engineVersion: string;
  costPolicy?: 'standingF2Only' | 'dailyOperatorCheck';
  maxDurationDays: number; horizonDays: number;
}
export interface ScenarioRun {
  id: string; parameters: ScenarioParameters; createdAt: string; updatedAt: string;
  status: string; jobId: string | null; ownsCapacity: boolean; cancelRequested: boolean;
  error: string | null; resultSha256: string | null; terminal: boolean;
}
export interface ScenarioMedicineResult {
  medicineId: string; name: string; selected: boolean;
  baselineFirstShortfallDay: number | null; scenarioFirstShortfallDay: number | null;
  baselineDeficitDays: number; scenarioDeficitDays: number;
  baselinePeakUnmetUnits: number; scenarioPeakUnmetUnits: number; additionalEndUnmetUnits: number;
  pendingCatchUpUnits: number; baselineBalances: number[]; scenarioBalances: number[];
}
export interface ScenarioResult {
  runId: string; baselineReleaseId: string; baselineSha256: string; engineVersion: string;
  sourceKind: 'fabric-what-if'; observedAt: string; horizonDays: number;
  assumptions: ScenarioParameters; medicines: ScenarioMedicineResult[]; limitations: string[];
}
