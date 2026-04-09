"use client";

import { useMemo, useState } from "react";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Pencil, Plus, Trash2 } from "lucide-react";
import {
  createProfile,
  deleteProfile,
  queryKeys,
  updateProfile,
  useProfilesQuery,
} from "@/lib/api";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Dialog, DialogContent, DialogTrigger } from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import type { SimulationProfile } from "@/types";

function emptyForm() {
  return {
    fullName: "",
    age: 30,
    occupation: "",
    formalityLevel: 3,
    interests: "",
    systemPrompt: "",
  };
}

export default function ProfilesPage() {
  const queryClient = useQueryClient();
  const { data: profiles = [], isLoading } = useProfilesQuery();
  const [dialogOpen, setDialogOpen] = useState(false);
  const [editing, setEditing] = useState<SimulationProfile | null>(null);
  const [form, setForm] = useState(emptyForm());

  const upsertMutation = useMutation({
    mutationFn: async () => {
      const payload = {
        fullName: form.fullName,
        age: form.age,
        occupation: form.occupation,
        formalityLevel: form.formalityLevel,
        interests: form.interests
          .split(",")
          .map((item) => item.trim())
          .filter(Boolean),
        systemPrompt: form.systemPrompt,
      };

      if (editing) {
        return updateProfile(editing.id, payload);
      }

      return createProfile(payload);
    },
    onSuccess: () => {
      setDialogOpen(false);
      setEditing(null);
      setForm(emptyForm());
      void queryClient.invalidateQueries({ queryKey: queryKeys.profiles });
    },
  });

  const deleteMutation = useMutation({
    mutationFn: deleteProfile,
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.profiles });
    },
  });

  const canSave = useMemo(
    () =>
      Boolean(
        form.fullName && form.occupation && form.systemPrompt && form.interests,
      ),
    [form],
  );

  return (
    <div className="space-y-6">
      <Card>
        <CardHeader className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
          <div>
            <CardTitle>Simulation profiles</CardTitle>
            <p className="mt-2 text-sm text-neutral-400">
              Persona prompts and interests for generated dialogs.
            </p>
          </div>
          <Dialog open={dialogOpen} onOpenChange={setDialogOpen}>
            <DialogTrigger asChild>
              <Button
                onClick={() => {
                  setEditing(null);
                  setForm(emptyForm());
                }}
              >
                <Plus className="size-4" />
                New profile
              </Button>
            </DialogTrigger>
            <DialogContent title={editing ? "Edit profile" : "Create profile"}>
              <div className="grid gap-4">
                <div className="grid gap-4 md:grid-cols-2">
                  <div className="space-y-2">
                    <Label>Full name</Label>
                    <Input
                      value={form.fullName}
                      onChange={(event) =>
                        setForm((current) => ({
                          ...current,
                          fullName: event.target.value,
                        }))
                      }
                    />
                  </div>
                  <div className="space-y-2">
                    <Label>Occupation</Label>
                    <Input
                      value={form.occupation}
                      onChange={(event) =>
                        setForm((current) => ({
                          ...current,
                          occupation: event.target.value,
                        }))
                      }
                    />
                  </div>
                  <div className="space-y-2">
                    <Label>Age</Label>
                    <Input
                      type="number"
                      value={form.age}
                      onChange={(event) =>
                        setForm((current) => ({
                          ...current,
                          age: Number(event.target.value),
                        }))
                      }
                    />
                  </div>
                  <div className="space-y-2">
                    <Label>Formality level</Label>
                    <Input
                      type="number"
                      min={1}
                      max={5}
                      value={form.formalityLevel}
                      onChange={(event) =>
                        setForm((current) => ({
                          ...current,
                          formalityLevel: Number(event.target.value),
                        }))
                      }
                    />
                  </div>
                </div>
                <div className="space-y-2">
                  <Label>Interests (comma separated)</Label>
                  <Input
                    value={form.interests}
                    onChange={(event) =>
                      setForm((current) => ({
                        ...current,
                        interests: event.target.value,
                      }))
                    }
                  />
                </div>
                <div className="space-y-2">
                  <Label>System prompt</Label>
                  <Textarea
                    value={form.systemPrompt}
                    onChange={(event) =>
                      setForm((current) => ({
                        ...current,
                        systemPrompt: event.target.value,
                      }))
                    }
                  />
                </div>
                <Button disabled={!canSave || upsertMutation.isPending} onClick={() => upsertMutation.mutate()}>
                  Save profile
                </Button>
              </div>
            </DialogContent>
          </Dialog>
        </CardHeader>
      </Card>

      {isLoading ? (
        <div className="text-neutral-400">Loading profiles...</div>
      ) : (
        <div className="grid gap-4 lg:grid-cols-2 xl:grid-cols-3">
          {profiles.map((profile, index) => (
            <Card key={profile.id} className={index % 2 === 0 ? "lg:translate-y-2" : ""}>
              <CardHeader>
                <div className="flex items-start justify-between gap-4">
                  <div>
                    <CardTitle>{profile.fullName}</CardTitle>
                    <div className="mt-3 text-sm text-neutral-400">
                      {profile.occupation} · Age {profile.age}
                    </div>
                  </div>
                  <Badge variant="warning">F{profile.formalityLevel}</Badge>
                </div>
              </CardHeader>
              <CardContent className="space-y-4">
                <div className="flex flex-wrap gap-2">
                  {profile.interests.map((interest) => (
                    <Badge key={interest} variant="neutral">
                      {interest}
                    </Badge>
                  ))}
                </div>
                <p className="line-clamp-5 text-sm leading-6 text-neutral-300">
                  {profile.systemPrompt}
                </p>
                <div className="flex gap-2">
                  <Button
                    variant="secondary"
                    onClick={() => {
                      setEditing(profile);
                      setForm({
                        fullName: profile.fullName,
                        age: profile.age,
                        occupation: profile.occupation,
                        formalityLevel: profile.formalityLevel,
                        interests: profile.interests.join(", "),
                        systemPrompt: profile.systemPrompt,
                      });
                      setDialogOpen(true);
                    }}
                  >
                    <Pencil className="size-4" />
                    Edit
                  </Button>
                  <Button
                    variant="danger"
                    onClick={() => deleteMutation.mutate(profile.id)}
                  >
                    <Trash2 className="size-4" />
                    Delete
                  </Button>
                </div>
              </CardContent>
            </Card>
          ))}
        </div>
      )}
    </div>
  );
}
