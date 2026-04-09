"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { useMutation } from "@tanstack/react-query";
import { ShieldCheck } from "lucide-react";
import { login } from "@/lib/api";
import { useAppStore } from "@/lib/store";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";

export default function LoginPage() {
  const router = useRouter();
  const setAuth = useAppStore((state) => state.setAuth);
  const token = useAppStore((state) => state.token);
  const hasHydrated = useAppStore((state) => state.hasHydrated);
  const [username, setUsername] = useState("admin");
  const [password, setPassword] = useState("WarmupAdmin123!");
  const [error, setError] = useState<string | null>(null);

  const mutation = useMutation({
    mutationFn: login,
    onSuccess: (payload) => {
      setAuth(payload);
      router.replace("/dashboard");
    },
    onError: (mutationError) => {
      setError(mutationError.message);
    },
  });

  useEffect(() => {
    if (hasHydrated && token) {
      router.replace("/dashboard");
    }
  }, [hasHydrated, router, token]);

  return (
    <div className="grid min-h-screen bg-[linear-gradient(135deg,rgba(217,119,6,0.18),transparent_38%),linear-gradient(180deg,#0b0c10,#111827)] px-5 py-8 md:grid-cols-[1.1fr_0.9fr] md:px-10">
      <section className="flex items-center border border-neutral-800 bg-neutral-950/70 p-8 md:p-12">
        <div className="max-w-xl">
          <div className="font-mono text-[10px] uppercase tracking-[0.4em] text-amber-400">
            Industrial console
          </div>
          <h1 className="mt-5 text-4xl font-semibold uppercase leading-tight tracking-[0.16em] text-neutral-100 md:text-5xl">
            Operate trust ramp with live line telemetry.
          </h1>
          <p className="mt-6 max-w-lg text-base leading-7 text-neutral-300">
            This panel controls warmup phases, simulated dialog behavior,
            orchestrator limits and real-time incident trails from a single
            backend-first console.
          </p>
        </div>
      </section>

      <section className="flex items-center justify-center border border-t-0 border-neutral-800 bg-neutral-950 md:border-l-0 md:border-t">
        <Card className="w-full max-w-md">
          <CardHeader>
            <div className="flex items-center justify-between">
              <CardTitle>Admin login</CardTitle>
              <ShieldCheck className="size-5 text-amber-400" />
            </div>
          </CardHeader>
          <CardContent>
            <form
              className="space-y-4"
              onSubmit={(event) => {
                event.preventDefault();
                setError(null);
                mutation.mutate({ username, password });
              }}
            >
              <div className="space-y-2">
                <Label htmlFor="username">Username</Label>
                <Input
                  id="username"
                  value={username}
                  onChange={(event) => setUsername(event.target.value)}
                />
              </div>
              <div className="space-y-2">
                <Label htmlFor="password">Password</Label>
                <Input
                  id="password"
                  type="password"
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                />
              </div>
              {error ? (
                <div className="border border-red-800 bg-red-950/60 px-3 py-2 text-sm text-red-200">
                  {error}
                </div>
              ) : null}
              <Button className="w-full" disabled={mutation.isPending}>
                {mutation.isPending ? "Authenticating..." : "Enter console"}
              </Button>
            </form>
          </CardContent>
        </Card>
      </section>
    </div>
  );
}
