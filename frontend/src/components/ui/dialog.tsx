"use client";

import * as DialogPrimitive from "@radix-ui/react-dialog";
import { X } from "lucide-react";
import { cn } from "@/lib/utils";

export const Dialog = DialogPrimitive.Root;
export const DialogTrigger = DialogPrimitive.Trigger;
export const DialogClose = DialogPrimitive.Close;

export function DialogContent({
  className,
  children,
  title,
}: {
  className?: string;
  children: React.ReactNode;
  title: string;
}) {
  return (
    <DialogPrimitive.Portal>
      <DialogPrimitive.Overlay className="fixed inset-0 bg-neutral-950/80 backdrop-blur-sm" />
      <DialogPrimitive.Content
        className={cn(
          "fixed left-1/2 top-1/2 z-50 w-[min(92vw,42rem)] -translate-x-1/2 -translate-y-1/2 border border-neutral-700 bg-neutral-950 shadow-[12px_12px_0_0_rgba(217,119,6,0.18)]",
          className,
        )}
      >
        <div className="flex items-center justify-between border-b border-neutral-800 px-5 py-4">
          <DialogPrimitive.Title className="font-mono text-xs uppercase tracking-[0.28em] text-neutral-200">
            {title}
          </DialogPrimitive.Title>
          <DialogPrimitive.Close className="text-neutral-400 transition-colors hover:text-neutral-100">
            <X className="size-4" />
          </DialogPrimitive.Close>
        </div>
        <div className="px-5 py-4">{children}</div>
      </DialogPrimitive.Content>
    </DialogPrimitive.Portal>
  );
}
