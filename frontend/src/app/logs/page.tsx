"use client";

import { useEffect, useMemo, useRef, useState } from "react";
import { useLogsQuery } from "@/lib/api";
import { useAppStore } from "@/lib/store";
import { formatDateTime, prettyJson } from "@/lib/utils";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";

export default function LogsPage() {
  const [instanceId, setInstanceId] = useState("");
  const [eventType, setEventType] = useState("");
  const [paused, setPaused] = useState(false);
  const { data: persistedLogs = [] } = useLogsQuery({
    instanceId: instanceId || undefined,
    eventType: eventType || undefined,
    limit: 120,
  });
  const realtimeLogs = useAppStore((state) => state.recentLogs);
  const containerRef = useRef<HTMLDivElement | null>(null);

  const mergedLogs = useMemo(() => {
    const recentMapped = realtimeLogs
      .filter((log) =>
        (!instanceId || log.instanceId === instanceId) &&
        (!eventType || log.eventType === eventType),
      )
      .map((log, index) => ({
        id: `${log.instanceId}-${log.occurredAt}-${index}`,
        instanceId: log.instanceId,
        eventType: log.eventType,
        detailJson: log.detail,
        occurredAt: log.occurredAt,
      }));

    const unique = new Map<string, (typeof recentMapped)[number]>();
    [...recentMapped, ...persistedLogs].forEach((log) => unique.set(log.id, log));
    return Array.from(unique.values()).sort((left, right) =>
      right.occurredAt.localeCompare(left.occurredAt),
    );
  }, [eventType, instanceId, persistedLogs, realtimeLogs]);

  useEffect(() => {
    if (!paused) {
      containerRef.current?.scrollTo({ top: 0, behavior: "smooth" });
    }
  }, [mergedLogs, paused]);

  return (
    <div className="space-y-6">
      <Card>
        <CardHeader className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
          <div>
            <CardTitle>Live log stream</CardTitle>
            <p className="mt-2 text-sm text-neutral-400">
              Combined initial fetch and real-time SignalR events.
            </p>
          </div>
          <div className="flex gap-3">
            <Button variant="secondary" onClick={() => setPaused((value) => !value)}>
              {paused ? "Resume stream" : "Pause stream"}
            </Button>
          </div>
        </CardHeader>
        <CardContent className="grid gap-4 md:grid-cols-[1fr_1fr_auto]">
          <div className="space-y-2">
            <Label>Instance id</Label>
            <Input value={instanceId} onChange={(event) => setInstanceId(event.target.value)} />
          </div>
          <div className="space-y-2">
            <Label>Event type</Label>
            <Input value={eventType} onChange={(event) => setEventType(event.target.value)} />
          </div>
        </CardContent>
      </Card>

      <Card>
        <CardContent className="max-h-[60vh] overflow-y-auto">
          <div className="space-y-4 py-4" ref={containerRef}>
            {mergedLogs.map((log) => (
              <div key={log.id} className="border border-neutral-800 bg-neutral-950 p-4">
                <div className="flex flex-col gap-3 md:flex-row md:items-center md:justify-between">
                  <div className="flex items-center gap-3">
                    <Badge variant="neutral">{log.eventType}</Badge>
                    <span className="font-mono text-[10px] uppercase tracking-[0.24em] text-neutral-500">
                      {log.instanceId}
                    </span>
                  </div>
                  <span className="text-xs text-neutral-500">
                    {formatDateTime(log.occurredAt)}
                  </span>
                </div>
                <pre className="mt-3 overflow-x-auto text-xs text-neutral-300">
                  {prettyJson(log.detailJson)}
                </pre>
              </div>
            ))}
          </div>
        </CardContent>
      </Card>
    </div>
  );
}
