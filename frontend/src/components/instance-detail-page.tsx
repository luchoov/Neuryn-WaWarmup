"use client";

import { useEffect, useMemo, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { getWarmupConnection, startWarmupConnection } from "@/lib/signalr";
import {
  queryKeys,
  reassignInstanceProfile,
  updateInstanceStatus,
  useInstanceQuery,
  useInstanceSessionsQuery,
  useLogsQuery,
  useProfilesQuery,
} from "@/lib/api";
import { useAppStore } from "@/lib/store";
import { formatDateTime, prettyJson } from "@/lib/utils";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Label } from "@/components/ui/label";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";

const statusVariants = {
  Idle: "neutral",
  Warming: "warning",
  Ready: "success",
  Banned: "danger",
  Error: "accent",
} as const;

export function InstanceDetailPage({ instanceId }: { instanceId: string }) {
  const queryClient = useQueryClient();
  const token = useAppStore((state) => state.token);
  const { data: instance, isLoading } = useInstanceQuery(instanceId);
  const { data: sessions = [] } = useInstanceSessionsQuery(instanceId);
  const { data: logs = [] } = useLogsQuery({ instanceId, limit: 100 });
  const { data: profiles = [] } = useProfilesQuery();
  const [selectedProfileId, setSelectedProfileId] = useState("");

  const updateStatusMutation = useMutation({
    mutationFn: (status: string) => updateInstanceStatus(instanceId, status),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.instance(instanceId) });
      void queryClient.invalidateQueries({ queryKey: ["instances"] });
    },
  });

  const reassignMutation = useMutation({
    mutationFn: (profileId: string) => reassignInstanceProfile(instanceId, profileId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.instance(instanceId) });
      void queryClient.invalidateQueries({ queryKey: ["instances"] });
    },
  });

  useEffect(() => {
    if (instance?.profileId) {
      setSelectedProfileId(instance.profileId);
    }
  }, [instance?.profileId]);

  useEffect(() => {
    if (!token) {
      return;
    }

    const connection = getWarmupConnection(() => useAppStore.getState().token);
    void startWarmupConnection(connection).then(() =>
      connection.invoke("SubscribeInstance", instanceId),
    );
  }, [instanceId, token]);

  const profile = useMemo(
    () => profiles.find((item) => item.id === instance?.profileId),
    [instance?.profileId, profiles],
  );

  if (isLoading || !instance) {
    return <div className="text-neutral-400">Loading instance details...</div>;
  }

  return (
    <div className="space-y-6">
      <Card>
        <CardHeader className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
          <div>
            <CardTitle>Instance dossier</CardTitle>
            <div className="mt-3 text-2xl font-semibold uppercase tracking-[0.18em] text-neutral-100">
              {instance.phoneNumber}
            </div>
          </div>

          <div className="flex flex-wrap gap-3">
            <Badge variant={statusVariants[instance.status]}>{instance.status}</Badge>
            {(["Idle", "Warming", "Ready", "Banned", "Error"] as const).map(
              (status) => (
                <Button
                  key={status}
                  variant={status === "Banned" ? "danger" : "secondary"}
                  size="sm"
                  onClick={() => updateStatusMutation.mutate(status)}
                >
                  {status}
                </Button>
              ),
            )}
          </div>
        </CardHeader>
        <CardContent className="grid gap-4 md:grid-cols-4">
          <div>
            <Label>Role</Label>
            <div className="mt-2 text-neutral-100">{instance.role}</div>
          </div>
          <div>
            <Label>Phase</Label>
            <div className="mt-2 text-neutral-100">{instance.phase}</div>
          </div>
          <div>
            <Label>TX today</Label>
            <div className="mt-2 text-neutral-100">
              {instance.dailyTxCount} / {instance.dailyTxLimit}
            </div>
          </div>
          <div>
            <Label>Updated</Label>
            <div className="mt-2 text-neutral-100">{formatDateTime(instance.updatedAt)}</div>
          </div>
        </CardContent>
      </Card>

      <Tabs defaultValue="sessions">
        <TabsList>
          <TabsTrigger value="sessions">Sessions</TabsTrigger>
          <TabsTrigger value="logs">Logs</TabsTrigger>
          <TabsTrigger value="profile">Profile</TabsTrigger>
        </TabsList>

        <TabsContent value="sessions">
          <Card>
            <CardHeader>
              <CardTitle>Conversation sessions</CardTitle>
            </CardHeader>
            <CardContent className="overflow-x-auto">
              <table className="w-full min-w-[720px] border-collapse text-left text-sm">
                <thead>
                  <tr className="border-b border-neutral-800 text-neutral-500">
                    <th className="py-3">Flow</th>
                    <th className="py-3">Turns</th>
                    <th className="py-3">Opened</th>
                    <th className="py-3">Closed</th>
                  </tr>
                </thead>
                <tbody>
                  {sessions.map((session) => (
                    <tr key={session.id} className="border-b border-neutral-900">
                      <td className="py-3 text-neutral-100">{session.flowType}</td>
                      <td className="py-3 text-neutral-300">{session.turnCount}</td>
                      <td className="py-3 text-neutral-300">{formatDateTime(session.openedAt)}</td>
                      <td className="py-3 text-neutral-300">
                        {session.closedAt ? formatDateTime(session.closedAt) : "Open"}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="logs">
          <Card>
            <CardHeader>
              <CardTitle>Warmup logs</CardTitle>
            </CardHeader>
            <CardContent className="space-y-4">
              {logs.map((log) => (
                <div key={log.id} className="border border-neutral-800 bg-neutral-950 p-4">
                  <div className="flex items-center justify-between gap-3">
                    <Badge variant="neutral">{log.eventType}</Badge>
                    <span className="font-mono text-[10px] uppercase tracking-[0.24em] text-neutral-500">
                      {formatDateTime(log.occurredAt)}
                    </span>
                  </div>
                  <pre className="mt-3 overflow-x-auto text-xs text-neutral-300">
                    {prettyJson(log.detailJson)}
                  </pre>
                </div>
              ))}
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="profile">
          <Card>
            <CardHeader>
              <CardTitle>Assigned profile</CardTitle>
            </CardHeader>
            <CardContent className="grid gap-6 md:grid-cols-[1fr_260px]">
              <div className="space-y-3">
                <div className="text-lg uppercase tracking-[0.16em] text-neutral-100">
                  {profile?.fullName ?? "Unknown profile"}
                </div>
                <div className="text-sm text-neutral-400">
                  {profile?.occupation} · Formality {profile?.formalityLevel}
                </div>
                <div className="flex flex-wrap gap-2">
                  {profile?.interests.map((interest) => (
                    <Badge key={interest} variant="warning">
                      {interest}
                    </Badge>
                  ))}
                </div>
                <p className="text-sm leading-6 text-neutral-300">
                  {profile?.systemPrompt}
                </p>
              </div>

              <div className="space-y-3 border border-neutral-800 bg-neutral-950 p-4">
                <Label htmlFor="profileId">Reassign profile</Label>
                <select
                  id="profileId"
                  value={selectedProfileId}
                  onChange={(event) => setSelectedProfileId(event.target.value)}
                  className="h-11 w-full border border-neutral-700 bg-neutral-950 px-3 text-sm text-neutral-100"
                >
                  {profiles.map((item) => (
                    <option key={item.id} value={item.id}>
                      {item.fullName}
                    </option>
                  ))}
                </select>
                <Button
                  className="w-full"
                  onClick={() => reassignMutation.mutate(selectedProfileId)}
                >
                  Save assignment
                </Button>
              </div>
            </CardContent>
          </Card>
        </TabsContent>
      </Tabs>
    </div>
  );
}
