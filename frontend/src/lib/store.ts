"use client";

import { create } from "zustand";
import { createJSONStorage, persist } from "zustand/middleware";
import type { AuthResponse, LogEventPayload } from "@/types";

type AppState = {
  token: string | null;
  expiresAt: string | null;
  role: string | null;
  hasHydrated: boolean;
  recentLogs: LogEventPayload[];
  orchestratorEnabled: boolean | null;
  setAuth: (payload: AuthResponse) => void;
  clearAuth: () => void;
  setHasHydrated: (value: boolean) => void;
  pushLog: (payload: LogEventPayload) => void;
  setOrchestratorEnabled: (value: boolean) => void;
};

export const useAppStore = create<AppState>()(
  persist(
    (set) => ({
      token: null,
      expiresAt: null,
      role: null,
      hasHydrated: false,
      recentLogs: [],
      orchestratorEnabled: null,
      setAuth: (payload) =>
        set({
          token: payload.token,
          expiresAt: payload.expiresAt,
          role: payload.role,
        }),
      clearAuth: () =>
        set({
          token: null,
          expiresAt: null,
          role: null,
          recentLogs: [],
          orchestratorEnabled: null,
        }),
      setHasHydrated: (value) => set({ hasHydrated: value }),
      pushLog: (payload) =>
        set((state) => ({
          recentLogs: [payload, ...state.recentLogs].slice(0, 30),
        })),
      setOrchestratorEnabled: (value) => set({ orchestratorEnabled: value }),
    }),
    {
      name: "warmup-platform-app",
      storage: createJSONStorage(() => localStorage),
      partialize: (state) => ({
        token: state.token,
        expiresAt: state.expiresAt,
        role: state.role,
        recentLogs: state.recentLogs,
        orchestratorEnabled: state.orchestratorEnabled,
      }),
      onRehydrateStorage: () => (state) => {
        state?.setHasHydrated(true);
      },
    },
  ),
);
