import { cva, type VariantProps } from "class-variance-authority";
import { cn } from "@/lib/utils";

const badgeVariants = cva(
  "inline-flex items-center rounded-none border px-2.5 py-1 text-[10px] font-semibold uppercase tracking-[0.24em]",
  {
    variants: {
      variant: {
        neutral: "border-neutral-700 bg-neutral-900 text-neutral-200",
        warning: "border-amber-700 bg-amber-950/80 text-amber-300",
        success: "border-emerald-700 bg-emerald-950/80 text-emerald-300",
        danger: "border-red-700 bg-red-950/80 text-red-300",
        accent: "border-orange-700 bg-orange-950/80 text-orange-300",
      },
    },
    defaultVariants: {
      variant: "neutral",
    },
  },
);

export function Badge({
  className,
  variant,
  children,
}: React.HTMLAttributes<HTMLDivElement> & VariantProps<typeof badgeVariants>) {
  return <div className={cn(badgeVariants({ variant, className }))}>{children}</div>;
}
