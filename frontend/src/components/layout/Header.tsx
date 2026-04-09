"use client";

import { usePathname } from "next/navigation";
import { LogOut, RadioTower } from "lucide-react";
import { useAppStore } from "@/lib/store";
import { Button } from "@/components/ui/button";

const titles: Record<string, string> = {
  "/dashboard": "Overview board",
  "/instances": "Line inventory",
  "/profiles": "Simulation profiles",
  "/entities": "External entities",
  "/orchestrator": "Ramp controller",
  "/logs": "Activity stream",
};

export function Header() {
  const pathname = usePathname();
  const clearAuth = useAppStore((state) => state.clearAuth);
  const orchestratorEnabled = useAppStore((state) => state.orchestratorEnabled);

  const pageTitle =
    Object.entries(titles).find(([route]) => pathname.startsWith(route))?.[1] ??
    "Warmup operations";

  return (
    <header className="relative border-b border-neutral-800 bg-neutral-950/90 px-5 py-4 backdrop-blur">
      <div className="absolute inset-x-0 top-0 h-full bg-[linear-gradient(120deg,rgba(217,119,6,0.14),transparent_48%,rgba(185,28,28,0.14))]" />
      <div className="relative flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
        <div>
          <div className="font-mono text-[10px] uppercase tracking-[0.36em] text-neutral-500">
            Operational view
          </div>
          <h2 className="mt-2 text-xl font-semibold uppercase tracking-[0.16em] text-neutral-100">
            {pageTitle}
          </h2>
        </div>

        <div className="flex items-center gap-3">
          <div className="flex items-center gap-3 border border-neutral-800 bg-neutral-900/80 px-4 py-2">
            <RadioTower
              className={
                orchestratorEnabled ? "size-4 text-emerald-400" : "size-4 text-red-400"
              }
            />
            <div>
              <div className="font-mono text-[10px] uppercase tracking-[0.28em] text-neutral-500">
                Orchestrator
              </div>
              <div className="text-sm uppercase tracking-[0.18em] text-neutral-100">
                {orchestratorEnabled ? "Online" : "Offline"}
              </div>
            </div>
          </div>

          <Button
            variant="ghost"
            onClick={() => {
              clearAuth();
              window.location.href = "/login";
            }}
          >
            <LogOut className="size-4" />
            Sign out
          </Button>
        </div>
      </div>
    </header>
  );
}
