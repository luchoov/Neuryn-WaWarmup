import { cn } from "@/lib/utils";

export function Input({
  className,
  ...props
}: React.InputHTMLAttributes<HTMLInputElement>) {
  return (
    <input
      className={cn(
        "h-11 w-full rounded-none border border-neutral-700 bg-neutral-950 px-3 text-sm text-neutral-100 outline-none transition-colors placeholder:text-neutral-500 focus:border-amber-500",
        className,
      )}
      {...props}
    />
  );
}
