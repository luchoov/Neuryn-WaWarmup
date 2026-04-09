export type InstanceRole = "Primary" | "Support";
export type InstanceStatus = "Idle" | "Warming" | "Ready" | "Banned" | "Error";
export type WarmupPhase = "Phase1" | "Phase2" | "Phase3";
export type FlowType = "PeerToPeer" | "External" | "PassiveGroup";

export interface ApiError {
  code: string;
  message: string;
}

export interface ApiEnvelope<T> {
  data: T | null;
  error: ApiError | null;
}

export interface CursorPage<T> {
  items: T[];
  nextCursor: string | null;
}

export interface AuthResponse {
  token: string;
  expiresAt: string;
  role: string;
}

export interface InstanceSummary {
  id: string;
  phoneNumber: string;
  role: InstanceRole;
  status: InstanceStatus;
  phase: WarmupPhase;
  dailyTxCount: number;
  dailyTxLimit: number;
  profileId: string;
  profileName: string;
  createdAt: string;
  updatedAt: string;
}

export interface WarmupLog {
  id: string;
  instanceId: string;
  eventType: string;
  detailJson: string;
  occurredAt: string;
}

export interface InstanceDetail extends Omit<InstanceSummary, "profileName"> {
  profileName: string;
  recentLogs: WarmupLog[];
}

export interface SimulationProfile {
  id: string;
  fullName: string;
  age: number;
  occupation: string;
  formalityLevel: number;
  interests: string[];
  systemPrompt: string;
  createdAt: string;
}

export interface PublicEntity {
  id: string;
  phoneNumber: string;
  name: string;
  triggerKeyword: string;
  category: string;
}

export interface ConversationSession {
  id: string;
  instanceAId: string;
  instanceBId: string | null;
  flowType: FlowType;
  turnCount: number;
  openedAt: string;
  closedAt: string | null;
}

export interface DailySessionPoint {
  date: string;
  totalSessions: number;
}

export interface DashboardStats {
  total: number;
  idle: number;
  warming: number;
  ready: number;
  banned: number;
  todaySessions: number;
  bannedToday: number;
  sessionsByDay: DailySessionPoint[];
}

export interface OrchestratorConfig {
  id: string;
  operationWindowStart: string;
  operationWindowEnd: string;
  timezone: string;
  globalEnabled: boolean;
  maxConcurrentInstances: number;
  phase1DailyLimit: number;
  phase2DailyLimit: number;
  phase3DailyLimit: number;
  updatedAt: string;
}

export interface LogEventPayload {
  instanceId: string;
  eventType: string;
  detail: string;
  occurredAt: string;
}

export interface InstanceStatusChangedEvent {
  instanceId: string;
  newStatus: InstanceStatus;
}

export interface SessionCompletedEvent {
  sessionId: string;
  instanceId: string;
  flowType: FlowType;
  turnCount: number;
}

export interface DailyStatsUpdatedEvent {
  date: string;
  totalSessions: number;
  bannedCount: number;
  readyCount: number;
}
