"use client";

import { useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Plus, Trash2 } from "lucide-react";
import {
  createEntity,
  deleteEntity,
  queryKeys,
  useEntitiesQuery,
} from "@/lib/api";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Dialog, DialogContent, DialogTrigger } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";

export default function EntitiesPage() {
  const queryClient = useQueryClient();
  const { data: entities = [], isLoading } = useEntitiesQuery();
  const [dialogOpen, setDialogOpen] = useState(false);
  const [form, setForm] = useState({
    phoneNumber: "",
    name: "",
    triggerKeyword: "",
    category: "",
  });

  const createMutation = useMutation({
    mutationFn: createEntity,
    onSuccess: () => {
      setDialogOpen(false);
      setForm({ phoneNumber: "", name: "", triggerKeyword: "", category: "" });
      void queryClient.invalidateQueries({ queryKey: queryKeys.entities });
    },
  });

  const deleteMutation = useMutation({
    mutationFn: deleteEntity,
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.entities });
    },
  });

  return (
    <div className="space-y-6">
      <Card>
        <CardHeader className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
          <div>
            <CardTitle>Public entities</CardTitle>
            <p className="mt-2 text-sm text-neutral-400">
              External destinations for manual or future flow expansion.
            </p>
          </div>
          <Dialog open={dialogOpen} onOpenChange={setDialogOpen}>
            <DialogTrigger asChild>
              <Button>
                <Plus className="size-4" />
                New entity
              </Button>
            </DialogTrigger>
            <DialogContent title="Create public entity">
              <div className="grid gap-4">
                {[
                  ["Phone number", "phoneNumber"],
                  ["Name", "name"],
                  ["Trigger keyword", "triggerKeyword"],
                  ["Category", "category"],
                ].map(([label, key]) => (
                  <div key={key} className="space-y-2">
                    <Label>{label}</Label>
                    <Input
                      value={form[key as keyof typeof form]}
                      onChange={(event) =>
                        setForm((current) => ({
                          ...current,
                          [key]: event.target.value,
                        }))
                      }
                    />
                  </div>
                ))}
                <Button onClick={() => createMutation.mutate(form)}>Save entity</Button>
              </div>
            </DialogContent>
          </Dialog>
        </CardHeader>
        <CardContent className="overflow-x-auto">
          {isLoading ? (
            <div className="text-neutral-400">Loading entities...</div>
          ) : (
            <table className="w-full min-w-[760px] border-collapse text-left text-sm">
              <thead>
                <tr className="border-b border-neutral-800 text-neutral-500">
                  <th className="py-3">Name</th>
                  <th className="py-3">Phone</th>
                  <th className="py-3">Keyword</th>
                  <th className="py-3">Category</th>
                  <th className="py-3">Actions</th>
                </tr>
              </thead>
              <tbody>
                {entities.map((entity) => (
                  <tr key={entity.id} className="border-b border-neutral-900">
                    <td className="py-4 text-neutral-100">{entity.name}</td>
                    <td className="py-4 text-neutral-300">{entity.phoneNumber}</td>
                    <td className="py-4 text-neutral-300">{entity.triggerKeyword}</td>
                    <td className="py-4 text-neutral-300">{entity.category}</td>
                    <td className="py-4">
                      <Button
                        variant="danger"
                        size="sm"
                        onClick={() => deleteMutation.mutate(entity.id)}
                      >
                        <Trash2 className="size-4" />
                      </Button>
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
