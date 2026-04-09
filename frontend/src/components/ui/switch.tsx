"use client";

import * as SwitchPrimitive from "@radix-ui/react-switch";
import { cn } from "@/lib/utils";

export function Switch({
  className,
  ...props
}: React.ComponentProps<typeof SwitchPrimitive.Root>) {
  return (
    <SwitchPrimitive.Root
      className={cn(
        "relative inline-flex h-7 w-14 items-center rounded-none border border-neutral-700 bg-neutral-950 data-[state=checked]:border-amber-500 data-[state=checked]:bg-amber-950/70",
        className,
      )}
      {...props}
    >
      <SwitchPrimitive.Thumb className="block size-5 translate-x-1 bg-neutral-300 transition-transform data-[state=checked]:translate-x-8 data-[state=checked]:bg-amber-400" />
    </SwitchPrimitive.Root>
  );
}
