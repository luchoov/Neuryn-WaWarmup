"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import {
  Activity,
  Binary,
  Boxes,
  FileSearch,
  LayoutDashboard,
  PhoneForwarded,
  Settings2,
  Users,
} from "lucide-react";
import { cn } from "@/lib/utils";

const items = [
  { href: "/dashboard", label: "Dashboard", icon: LayoutDashboard },
  { href: "/instances", label: "Instances", icon: PhoneForwarded },
  { href: "/profiles", label: "Profiles", icon: Users },
  { href: "/entities", label: "Entities", icon: Boxes },
  { href: "/orchestrator", label: "Orchestrator", icon: Settings2 },
  { href: "/logs", label: "Logs", icon: FileSearch },
];

export function Sidebar() {
  const pathname = usePathname();

  return (
    <aside className="relative border-b border-neutral-800 bg-neutral-950/95 md:min-h-screen md:border-b-0 md:border-r">
      <div className="absolute inset-x-0 top-0 h-24 bg-[linear-gradient(135deg,rgba(217,119,6,0.22),transparent_55%)]" />
      <div className="relative px-5 pb-5 pt-6">
        <div className="flex items-start justify-between border-b border-neutral-800 pb-5">
          <div>
            <div className="font-mono text-[10px] uppercase tracking-[0.4em] text-amber-400">
              Warmup
            </div>
            <h1 className="mt-3 text-2xl font-semibold uppercase tracking-[0.18em] text-neutral-100">
              Platform
            </h1>
          </div>
          <div className="flex flex-col items-end gap-2">
            <Binary className="size-5 text-amber-500" />
            <Activity className="size-4 text-neutral-500" />
          </div>
        </div>

        <nav className="mt-6 grid gap-2 md:mt-10">
          {items.map((item, index) => {
            const Icon = item.icon;
            const active = pathname === item.href || pathname.startsWith(`${item.href}/`);

            return (
              <Link
                key={item.href}
                href={item.href}
                className={cn(
                  "group relative flex items-center justify-between border px-4 py-3 transition-all",
                  active
                    ? "border-amber-600 bg-amber-950/60 text-amber-300"
                    : "border-neutral-800 bg-neutral-950 text-neutral-400 hover:border-neutral-600 hover:text-neutral-100",
                )}
                style={{
                  transform: `translateX(${active ? 0 : index % 2 === 0 ? "0px" : "8px"})`,
                }}
              >
                <div className="flex items-center gap-3">
                  <Icon className="size-4" />
                  <span className="font-mono text-xs uppercase tracking-[0.28em]">
                    {item.label}
                  </span>
                </div>
                <span className="text-[10px] uppercase tracking-[0.24em] text-neutral-500">
                  {String(index + 1).padStart(2, "0")}
                </span>
              </Link>
            );
          })}
        </nav>
      </div>
    </aside>
  );
}
