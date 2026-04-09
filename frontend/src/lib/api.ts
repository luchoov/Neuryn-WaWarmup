"use client";

import {
  useQuery,
  type UseQueryOptions,
  type UseQueryResult,
} from "@tanstack/react-query";
import { useAppStore } from "@/lib/store";
import type {
  ApiEnvelope,
  AuthResponse,
  ConversationSession,
  CursorPage,
  DashboardStats,
  InstanceDetail,
  InstanceSummary,
  OrchestratorConfig,
  PublicEntity,
  SimulationProfile,
  WarmupLog,
} from "@/types";

const API_BASE_URL = process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5000";

export const queryKeys = {
  dashboard: ["dashboard"] as const,
  instances: (filters: Record<string, string | number | undefined>) =>
    ["instances", filters] as const,
  instance: (id: string) => ["instance", id] as const,
  instanceSessions: (id: string) => ["instance-sessions", id] as const,
  profiles: ["profiles"] as const,
  entities: ["entities"] as const,
  orchestrator: ["orchestrator"] as const,
  logs: (filters: Record<string, string | number | undefined>) =>
    ["logs", filters] as const,
};

export class ApiClientError extends Error {
  constructor(
    message: string,
    public readonly code?: string,
    public readonly status?: number,
  ) {
    super(message);
  }
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const token = useAppStore.getState().token;
  const headers = new Headers(init.headers);
  headers.set("Content-Type", "application/json");
  if (token) {
    headers.set("Authorization", `Bearer ${token}`);
  }

  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...init,
    headers,
    credentials: "include",
  });

  const envelope = (await response.json()) as ApiEnvelope<T>;
  if (!response.ok || envelope.error) {
    if (response.status === 401) {
      useAppStore.getState().clearAuth();
    }

    throw new ApiClientError(
      envelope.error?.message ?? "The request failed.",
      envelope.error?.code,
      response.status,
    );
  }

  return envelope.data as T;
}

function buildSearchParams(
  input: Record<string, string | number | undefined | null>,
): string {
  const params = new URLSearchParams();
  Object.entries(input).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== "") {
      params.set(key, String(value));
    }
  });

  const query = params.toString();
  return query ? `?${query}` : "";
}

export function login(payload: { username: string; password: string }) {
  return request<AuthResponse>("/api/v1/auth/login", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function getDashboardStats() {
  return request<DashboardStats>("/api/v1/dashboard/stats");
}

export function getInstances(filters: {
  status?: string;
  role?: string;
  cursor?: string;
  limit?: number;
}) {
  return request<CursorPage<InstanceSummary>>(
    `/api/v1/instances${buildSearchParams(filters)}`,
  );
}

export function createInstance(payload: {
  phoneNumber: string;
  role: string;
  profileId: string;
  status?: string;
}) {
  return request<InstanceSummary>("/api/v1/instances", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function getInstance(id: string) {
  return request<InstanceDetail>(`/api/v1/instances/${id}`);
}

export function getInstanceSessions(id: string) {
  return request<ConversationSession[]>(`/api/v1/instances/${id}/sessions`);
}

export function updateInstanceStatus(id: string, status: string) {
  return request<InstanceSummary>(`/api/v1/instances/${id}/status`, {
    method: "PATCH",
    body: JSON.stringify({ status }),
  });
}

export function reassignInstanceProfile(id: string, profileId: string) {
  return request<InstanceSummary>(`/api/v1/instances/${id}/profile`, {
    method: "PATCH",
    body: JSON.stringify({ profileId }),
  });
}

export function deleteInstance(id: string) {
  return request<{ deleted: boolean }>(`/api/v1/instances/${id}`, {
    method: "DELETE",
  });
}

export function getProfiles() {
  return request<SimulationProfile[]>("/api/v1/profiles");
}

export function createProfile(payload: {
  fullName: string;
  age: number;
  occupation: string;
  formalityLevel: number;
  interests: string[];
  systemPrompt: string;
}) {
  return request<SimulationProfile>("/api/v1/profiles", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function updateProfile(
  id: string,
  payload: {
    fullName: string;
    age: number;
    occupation: string;
    formalityLevel: number;
    interests: string[];
    systemPrompt: string;
  },
) {
  return request<SimulationProfile>(`/api/v1/profiles/${id}`, {
    method: "PUT",
    body: JSON.stringify(payload),
  });
}

export function deleteProfile(id: string) {
  return request<{ deleted: boolean }>(`/api/v1/profiles/${id}`, {
    method: "DELETE",
  });
}

export function getEntities() {
  return request<PublicEntity[]>("/api/v1/entities");
}

export function createEntity(payload: {
  phoneNumber: string;
  name: string;
  triggerKeyword: string;
  category: string;
}) {
  return request<PublicEntity>("/api/v1/entities", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function deleteEntity(id: string) {
  return request<{ deleted: boolean }>(`/api/v1/entities/${id}`, {
    method: "DELETE",
  });
}

export function getOrchestratorConfig() {
  return request<OrchestratorConfig>("/api/v1/orchestrator/config");
}

export function updateOrchestratorConfig(payload: {
  operationWindowStart: string;
  operationWindowEnd: string;
  timezone: string;
  globalEnabled: boolean;
  maxConcurrentInstances: number;
  phase1DailyLimit: number;
  phase2DailyLimit: number;
  phase3DailyLimit: number;
}) {
  return request<OrchestratorConfig>("/api/v1/orchestrator/config", {
    method: "PUT",
    body: JSON.stringify(payload),
  });
}

export function toggleOrchestrator(enabled: boolean) {
  return request<OrchestratorConfig>("/api/v1/orchestrator/toggle", {
    method: "POST",
    body: JSON.stringify({ enabled }),
  });
}

export function getLogs(filters: {
  instanceId?: string;
  eventType?: string;
  limit?: number;
}) {
  return request<WarmupLog[]>(`/api/v1/logs${buildSearchParams(filters)}`);
}

function buildQueryHook<TData, TQueryKey extends readonly unknown[]>(
  queryKey: TQueryKey,
  queryFn: () => Promise<TData>,
  options?: Omit<
    UseQueryOptions<TData, Error, TData, TQueryKey>,
    "queryKey" | "queryFn"
  >,
): UseQueryResult<TData, Error> {
  return useQuery({
    queryKey,
    queryFn,
    staleTime: 20_000,
    ...options,
  });
}

export function useDashboardStatsQuery() {
  return buildQueryHook(queryKeys.dashboard, getDashboardStats);
}

export function useInstancesQuery(filters: {
  status?: string;
  role?: string;
  cursor?: string;
  limit?: number;
}) {
  return buildQueryHook(queryKeys.instances(filters), () => getInstances(filters));
}

export function useInstanceQuery(id: string) {
  return buildQueryHook(queryKeys.instance(id), () => getInstance(id), {
    enabled: Boolean(id),
  });
}

export function useInstanceSessionsQuery(id: string) {
  return buildQueryHook(
    queryKeys.instanceSessions(id),
    () => getInstanceSessions(id),
    { enabled: Boolean(id) },
  );
}

export function useProfilesQuery() {
  return buildQueryHook(queryKeys.profiles, getProfiles);
}

export function useEntitiesQuery() {
  return buildQueryHook(queryKeys.entities, getEntities);
}

export function useOrchestratorConfigQuery() {
  return buildQueryHook(queryKeys.orchestrator, getOrchestratorConfig);
}

export function useLogsQuery(filters: {
  instanceId?: string;
  eventType?: string;
  limit?: number;
}) {
  return buildQueryHook(queryKeys.logs(filters), () => getLogs(filters));
}
