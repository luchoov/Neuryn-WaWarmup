"use client";

import { Activity, Ban, Flame, Layers, Radio } from "lucide-react";
import {
  CartesianGrid,
  Line,
  LineChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import { useDashboardStatsQuery } from "@/lib/api";
import { useAppStore } from "@/lib/store";
import { formatDate, formatDateTime } from "@/lib/utils";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";

export default function DashboardPage() {
  const { data, isLoading } = useDashboardStatsQuery();
  const recentLogs = useAppStore((state) => state.recentLogs);

  if (isLoading || !data) {
    return <div className="text-neutral-400">Loading dashboard...</div>;
  }

  const cards = [
    { label: "Total instances", value: data.total, icon: Layers },
    { label: "Warming", value: data.warming, icon: Flame },
    { label: "Ready", value: data.ready, icon: Radio },
    { label: "Banned today", value: data.bannedToday, icon: Ban },
  ];

  return (
    <div className="space-y-6">
      <section className="grid gap-4 md:grid-cols-4">
        {cards.map((card, index) => {
          const Icon = card.icon;
          return (
            <Card key={card.label} className={index % 2 === 0 ? "md:-translate-y-2" : ""}>
              <CardHeader>
                <CardTitle>{card.label}</CardTitle>
              </CardHeader>
              <CardContent className="flex items-end justify-between">
                <div className="text-4xl font-semibold text-neutral-100">{card.value}</div>
                <Icon className="size-6 text-amber-400" />
              </CardContent>
            </Card>
          );
        })}
      </section>

      <section className="grid gap-6 xl:grid-cols-[1.2fr_0.8fr]">
        <Card>
          <CardHeader>
            <CardTitle>Sessions over last 7 days</CardTitle>
          </CardHeader>
          <CardContent className="h-[320px]">
            <ResponsiveContainer width="100%" height="100%">
              <LineChart data={data.sessionsByDay}>
                <CartesianGrid stroke="rgba(229,231,235,0.08)" strokeDasharray="2 6" />
                <XAxis
                  dataKey="date"
                  tickFormatter={formatDate}
                  stroke="#8f96a3"
                  tick={{ fill: "#8f96a3", fontSize: 12 }}
                />
                <YAxis stroke="#8f96a3" tick={{ fill: "#8f96a3", fontSize: 12 }} />
                <Tooltip
                  contentStyle={{
                    backgroundColor: "#111827",
                    border: "1px solid #2a2f3a",
                    color: "#e5e7eb",
                  }}
                />
                <Line
                  type="monotone"
                  dataKey="totalSessions"
                  stroke="#d97706"
                  strokeWidth={3}
                  dot={{ fill: "#d97706", r: 3 }}
                />
              </LineChart>
            </ResponsiveContainer>
          </CardContent>
        </Card>

        <Card>
          <CardHeader>
            <CardTitle>Recent activity</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            {recentLogs.length === 0 ? (
              <div className="text-sm text-neutral-500">
                Waiting for live events from SignalR...
              </div>
            ) : (
              recentLogs.slice(0, 10).map((log) => (
                <div key={`${log.instanceId}-${log.occurredAt}-${log.eventType}`} className="border border-neutral-800 bg-neutral-950 p-4">
                  <div className="flex items-center justify-between gap-3">
                    <div className="flex items-center gap-3 text-neutral-100">
                      <Activity className="size-4 text-amber-400" />
                      <span className="font-mono text-xs uppercase tracking-[0.24em]">
                        {log.eventType}
                      </span>
                    </div>
                    <span className="text-xs text-neutral-500">
                      {formatDateTime(log.occurredAt)}
                    </span>
                  </div>
                  <div className="mt-2 text-sm text-neutral-400">
                    Instance {log.instanceId}
                  </div>
                </div>
              ))
            )}
          </CardContent>
        </Card>
      </section>
    </div>
  );
}
