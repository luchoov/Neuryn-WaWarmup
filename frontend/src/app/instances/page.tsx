"use client";

import Link from "next/link";
import { useMemo, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Plus, Trash2 } from "lucide-react";
import {
  createInstance,
  deleteInstance,
  queryKeys,
  updateInstanceStatus,
  useInstancesQuery,
  useProfilesQuery,
} from "@/lib/api";
import { formatDateTime } from "@/lib/utils";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Dialog, DialogContent, DialogTrigger } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";

const statusVariants = {
  Idle: "neutral",
  Warming: "warning",
  Ready: "success",
  Banned: "danger",
  Error: "accent",
} as const;

export default function InstancesPage() {
  const queryClient = useQueryClient();
  const [statusFilter, setStatusFilter] = useState("");
  const [roleFilter, setRoleFilter] = useState("");
  const [dialogOpen, setDialogOpen] = useState(false);
  const [form, setForm] = useState({
    phoneNumber: "",
    role: "Primary",
    profileId: "",
    status: "Warming",
  });

  const { data, isLoading } = useInstancesQuery({
    status: statusFilter || undefined,
    role: roleFilter || undefined,
    limit: 50,
  });
  const { data: profiles = [] } = useProfilesQuery();

  const createMutation = useMutation({
    mutationFn: createInstance,
    onSuccess: () => {
      setDialogOpen(false);
      setForm({ phoneNumber: "", role: "Primary", profileId: "", status: "Warming" });
      void queryClient.invalidateQueries({ queryKey: ["instances"] });
      void queryClient.invalidateQueries({ queryKey: queryKeys.dashboard });
    },
  });

  const deleteMutation = useMutation({
    mutationFn: deleteInstance,
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["instances"] });
      void queryClient.invalidateQueries({ queryKey: queryKeys.dashboard });
    },
  });

  const statusMutation = useMutation({
    mutationFn: ({ id, status }: { id: string; status: string }) =>
      updateInstanceStatus(id, status),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["instances"] });
      void queryClient.invalidateQueries({ queryKey: queryKeys.dashboard });
    },
  });

  const canCreate = useMemo(
    () => Boolean(form.phoneNumber && form.role && form.profileId),
    [form.phoneNumber, form.profileId, form.role],
  );

  return (
    <div className="space-y-6">
      <Card>
        <CardHeader className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
          <div>
            <CardTitle>Instance matrix</CardTitle>
            <p className="mt-2 text-sm text-neutral-400">
              Primary and support lines with live warmup status.
            </p>
          </div>
          <div className="flex flex-col gap-3 md:flex-row">
            <select
              value={statusFilter}
              onChange={(event) => setStatusFilter(event.target.value)}
              className="h-11 border border-neutral-700 bg-neutral-950 px-3 text-sm text-neutral-100"
            >
              <option value="">All statuses</option>
              <option value="Idle">Idle</option>
              <option value="Warming">Warming</option>
              <option value="Ready">Ready</option>
              <option value="Banned">Banned</option>
              <option value="Error">Error</option>
            </select>
            <select
              value={roleFilter}
              onChange={(event) => setRoleFilter(event.target.value)}
              className="h-11 border border-neutral-700 bg-neutral-950 px-3 text-sm text-neutral-100"
            >
              <option value="">All roles</option>
              <option value="Primary">Primary</option>
              <option value="Support">Support</option>
            </select>
            <Dialog open={dialogOpen} onOpenChange={setDialogOpen}>
              <DialogTrigger asChild>
                <Button>
                  <Plus className="size-4" />
                  New instance
                </Button>
              </DialogTrigger>
              <DialogContent title="Create instance">
                <div className="grid gap-4">
                  <div className="space-y-2">
                    <Label htmlFor="phoneNumber">Phone number</Label>
                    <Input
                      id="phoneNumber"
                      value={form.phoneNumber}
                      onChange={(event) =>
                        setForm((current) => ({
                          ...current,
                          phoneNumber: event.target.value,
                        }))
                      }
                    />
                  </div>
                  <div className="space-y-2">
                    <Label htmlFor="role">Role</Label>
                    <select
                      id="role"
                      value={form.role}
                      onChange={(event) =>
                        setForm((current) => ({
                          ...current,
                          role: event.target.value,
                          status:
                            event.target.value === "Primary" ? "Warming" : "Idle",
                        }))
                      }
                      className="h-11 w-full border border-neutral-700 bg-neutral-950 px-3 text-sm text-neutral-100"
                    >
                      <option value="Primary">Primary</option>
                      <option value="Support">Support</option>
                    </select>
                  </div>
                  <div className="space-y-2">
                    <Label htmlFor="profileId">Profile</Label>
                    <select
                      id="profileId"
                      value={form.profileId}
                      onChange={(event) =>
                        setForm((current) => ({
                          ...current,
                          profileId: event.target.value,
                        }))
                      }
                      className="h-11 w-full border border-neutral-700 bg-neutral-950 px-3 text-sm text-neutral-100"
                    >
                      <option value="">Select profile</option>
                      {profiles.map((profile) => (
                        <option key={profile.id} value={profile.id}>
                          {profile.fullName}
                        </option>
                      ))}
                    </select>
                  </div>
                  <Button
                    disabled={!canCreate || createMutation.isPending}
                    onClick={() => createMutation.mutate(form)}
                  >
                    Save instance
                  </Button>
                </div>
              </DialogContent>
            </Dialog>
          </div>
        </CardHeader>

        <CardContent className="overflow-x-auto">
          {isLoading ? (
            <div className="text-neutral-400">Loading instances...</div>
          ) : (
            <table className="w-full min-w-[1080px] border-collapse text-left text-sm">
              <thead>
                <tr className="border-b border-neutral-800 text-neutral-500">
                  <th className="py-3">Number</th>
                  <th className="py-3">Role</th>
                  <th className="py-3">Status</th>
                  <th className="py-3">Phase</th>
                  <th className="py-3">TX</th>
                  <th className="py-3">Profile</th>
                  <th className="py-3">Updated</th>
                  <th className="py-3">Actions</th>
                </tr>
              </thead>
              <tbody>
                {data?.items.map((instance) => (
                  <tr key={instance.id} className="border-b border-neutral-900">
                    <td className="py-4 text-neutral-100">{instance.phoneNumber}</td>
                    <td className="py-4 text-neutral-300">{instance.role}</td>
                    <td className="py-4">
                      <Badge variant={statusVariants[instance.status]}>
                        {instance.status}
                      </Badge>
                    </td>
                    <td className="py-4 text-neutral-300">{instance.phase}</td>
                    <td className="py-4 text-neutral-300">
                      {instance.dailyTxCount} / {instance.dailyTxLimit}
                    </td>
                    <td className="py-4 text-neutral-300">{instance.profileName}</td>
                    <td className="py-4 text-neutral-300">
                      {formatDateTime(instance.updatedAt)}
                    </td>
                    <td className="py-4">
                      <div className="flex flex-wrap gap-2">
                        <Button size="sm" variant="secondary" asChild>
                          <Link href={`/instances/${instance.id}`}>Open</Link>
                        </Button>
                        <Button
                          size="sm"
                          variant="ghost"
                          onClick={() =>
                            statusMutation.mutate({
                              id: instance.id,
                              status:
                                instance.status === "Ready" ? "Warming" : "Ready",
                            })
                          }
                        >
                          Toggle ready
                        </Button>
                        <Button
                          size="sm"
                          variant="danger"
                          onClick={() => deleteMutation.mutate(instance.id)}
                        >
                          <Trash2 className="size-4" />
                        </Button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </CardContent>
      </Card>
    </div>
  );
}
