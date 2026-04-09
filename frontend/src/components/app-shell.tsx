"use client";

import { useEffect } from "react";
import { usePathname, useRouter } from "next/navigation";
import { useQueryClient } from "@tanstack/react-query";
import { Header } from "@/components/layout/Header";
import { Sidebar } from "@/components/layout/Sidebar";
import { queryKeys, useOrchestratorConfigQuery } from "@/lib/api";
import { getWarmupConnection, startWarmupConnection } from "@/lib/signalr";
import { useAppStore } from "@/lib/store";
import type {
  DailyStatsUpdatedEvent,
  InstanceStatusChangedEvent,
  LogEventPayload,
  SessionCompletedEvent,
} from "@/types";

export function AppShell({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();
  const router = useRouter();
  const queryClient = useQueryClient();
  const token = useAppStore((state) => state.token);
  const hasHydrated = useAppStore((state) => state.hasHydrated);
  const pushLog = useAppStore((state) => state.pushLog);
  const setOrchestratorEnabled = useAppStore(
    (state) => state.setOrchestratorEnabled,
  );
  const isLoginPage = pathname === "/login";

  const orchestratorQuery = useOrchestratorConfigQuery();

  useEffect(() => {
    if (orchestratorQuery.data) {
      setOrchestratorEnabled(orchestratorQuery.data.globalEnabled);
    }
  }, [orchestratorQuery.data, setOrchestratorEnabled]);

  useEffect(() => {
    if (!hasHydrated || isLoginPage) {
      return;
    }

    if (!token) {
      router.replace("/login");
    }
  }, [hasHydrated, isLoginPage, router, token]);

  useEffect(() => {
    if (!token || isLoginPage) {
      return;
    }

    const connection = getWarmupConnection(() => useAppStore.getState().token);

    const handleLog = (payload: LogEventPayload) => {
      pushLog(payload);
      void queryClient.invalidateQueries({ queryKey: ["logs"] });
      void queryClient.invalidateQueries({ queryKey: queryKeys.dashboard });
      void queryClient.invalidateQueries({ queryKey: ["instance"] });
    };

    const handleStatus = (_payload: InstanceStatusChangedEvent) => {
      void queryClient.invalidateQueries({ queryKey: ["instances"] });
      void queryClient.invalidateQueries({ queryKey: ["instance"] });
      void queryClient.invalidateQueries({ queryKey: queryKeys.dashboard });
    };

    const handleSession = (_payload: SessionCompletedEvent) => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.dashboard });
      void queryClient.invalidateQueries({ queryKey: ["instance-sessions"] });
      void queryClient.invalidateQueries({ queryKey: ["instances"] });
    };

    const handleDaily = (_payload: DailyStatsUpdatedEvent) => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.dashboard });
      void queryClient.invalidateQueries({ queryKey: ["instances"] });
    };

    connection.off("LogEvent");
    connection.off("InstanceStatusChanged");
    connection.off("SessionCompleted");
    connection.off("DailyStatsUpdated");
    connection.on("LogEvent", handleLog);
    connection.on("InstanceStatusChanged", handleStatus);
    connection.on("SessionCompleted", handleSession);
    connection.on("DailyStatsUpdated", handleDaily);

    void startWarmupConnection(connection).then(() =>
      connection.invoke("SubscribeDashboard"),
    );

    return () => {
      connection.off("LogEvent", handleLog);
      connection.off("InstanceStatusChanged", handleStatus);
      connection.off("SessionCompleted", handleSession);
      connection.off("DailyStatsUpdated", handleDaily);
    };
  }, [isLoginPage, pushLog, queryClient, token]);

  if (!hasHydrated) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-neutral-950 text-neutral-300">
        Booting operations shell...
      </div>
    );
  }

  if (isLoginPage) {
    return children;
  }

  if (!token) {
    return null;
  }

  return (
    <div className="md:grid md:min-h-screen md:grid-cols-[290px_minmax(0,1fr)]">
      <Sidebar />
      <div className="min-w-0">
        <Header />
        <main className="min-h-[calc(100vh-89px)] bg-[linear-gradient(180deg,rgba(17,24,39,0.96),rgba(10,10,10,0.98))] px-5 py-6">
          {children}
        </main>
      </div>
    </div>
  );
}
