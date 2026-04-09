"use client";

import { useEffect, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import {
  queryKeys,
  toggleOrchestrator,
  updateOrchestratorConfig,
  useOrchestratorConfigQuery,
} from "@/lib/api";
import { useAppStore } from "@/lib/store";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Switch } from "@/components/ui/switch";

export default function OrchestratorPage() {
  const queryClient = useQueryClient();
  const setOrchestratorEnabled = useAppStore(
    (state) => state.setOrchestratorEnabled,
  );
  const { data, isLoading } = useOrchestratorConfigQuery();
  const [form, setForm] = useState({
    operationWindowStart: "08:00",
    operationWindowEnd: "23:00",
    timezone: "America/Argentina/Cordoba",
    globalEnabled: true,
    maxConcurrentInstances: 10,
    phase1DailyLimit: 5,
    phase2DailyLimit: 15,
    phase3DailyLimit: 40,
  });

  useEffect(() => {
    if (data) {
      setForm(data);
      setOrchestratorEnabled(data.globalEnabled);
    }
  }, [data, setOrchestratorEnabled]);

  const saveMutation = useMutation({
    mutationFn: updateOrchestratorConfig,
    onSuccess: (payload) => {
      setOrchestratorEnabled(payload.globalEnabled);
      void queryClient.invalidateQueries({ queryKey: queryKeys.orchestrator });
    },
  });

  const toggleMutation = useMutation({
    mutationFn: toggleOrchestrator,
    onSuccess: (payload) => {
      setForm((current) => ({ ...current, globalEnabled: payload.globalEnabled }));
      setOrchestratorEnabled(payload.globalEnabled);
      void queryClient.invalidateQueries({ queryKey: queryKeys.orchestrator });
    },
  });

  if (isLoading || !data) {
    return <div className="text-neutral-400">Loading orchestrator...</div>;
  }

  return (
    <div className="space-y-6">
      <Card>
        <CardHeader className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
          <div>
            <CardTitle>Ramp controller</CardTitle>
            <p className="mt-2 text-sm text-neutral-400">
              Operating windows, concurrency and per-phase daily limits.
            </p>
          </div>
          <div className="flex items-center gap-4 border border-neutral-800 bg-neutral-950 px-4 py-3">
            <div>
              <div className="font-mono text-[10px] uppercase tracking-[0.28em] text-neutral-500">
                Global state
              </div>
              <div className="text-sm uppercase tracking-[0.18em] text-neutral-100">
                {form.globalEnabled ? "Enabled" : "Disabled"}
              </div>
            </div>
            <Switch
              checked={form.globalEnabled}
              onCheckedChange={(checked) => toggleMutation.mutate(checked)}
            />
          </div>
        </CardHeader>
        <CardContent className="grid gap-6 md:grid-cols-2">
          <div className="space-y-4">
            <div className="grid gap-4 md:grid-cols-2">
              <div className="space-y-2">
                <Label>Window start</Label>
                <Input
                  type="time"
                  value={form.operationWindowStart}
                  onChange={(event) =>
                    setForm((current) => ({
                      ...current,
                      operationWindowStart: event.target.value,
                    }))
                  }
                />
              </div>
              <div className="space-y-2">
                <Label>Window end</Label>
                <Input
                  type="time"
                  value={form.operationWindowEnd}
                  onChange={(event) =>
                    setForm((current) => ({
                      ...current,
                      operationWindowEnd: event.target.value,
                    }))
                  }
                />
              </div>
            </div>
            <div className="space-y-2">
              <Label>Timezone</Label>
              <Input
                value={form.timezone}
                onChange={(event) =>
                  setForm((current) => ({ ...current, timezone: event.target.value }))
                }
              />
            </div>
            <div className="space-y-2">
              <Label>Max concurrent instances</Label>
              <Input
                type="number"
                value={form.maxConcurrentInstances}
                onChange={(event) =>
                  setForm((current) => ({
                    ...current,
                    maxConcurrentInstances: Number(event.target.value),
                  }))
                }
              />
            </div>
          </div>

          <div className="grid gap-4">
            {[
              ["Phase 1 daily limit", "phase1DailyLimit"],
              ["Phase 2 daily limit", "phase2DailyLimit"],
              ["Phase 3 daily limit", "phase3DailyLimit"],
            ].map(([label, key]) => (
              <div key={key} className="space-y-2">
                <Label>{label}</Label>
                <Input
                  type="number"
                  value={form[key as keyof typeof form] as number}
                  onChange={(event) =>
                    setForm((current) => ({
                      ...current,
                      [key]: Number(event.target.value),
                    }))
                  }
                />
              </div>
            ))}
          </div>
        </CardContent>
      </Card>

      <Button onClick={() => saveMutation.mutate(form)}>
        Save configuration
      </Button>
    </div>
  );
}
