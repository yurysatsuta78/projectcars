import type { HTMLAttributes } from 'react';
import { cn } from '@/shared/lib/cn';

export type BadgeVariant = 'default' | 'orange' | 'gold' | 'success' | 'danger' | 'muted';

export interface BadgeProps extends HTMLAttributes<HTMLSpanElement> {
  variant?: BadgeVariant;
}

const VARIANT_CLASSES: Record<BadgeVariant, string> = {
  default: 'bg-white/10 text-zinc-200 border-white/15',
  orange: 'bg-ember-500/15 text-ember-300 border-ember-500/35',
  gold: 'bg-gold-400/15 text-gold-300 border-gold-400/35',
  success: 'bg-emerald-500/15 text-emerald-300 border-emerald-500/35',
  danger: 'bg-red-500/15 text-red-300 border-red-500/35',
  muted: 'bg-zinc-700/40 text-zinc-400 border-zinc-600/40',
};

export function Badge({ variant = 'default', className, ...rest }: BadgeProps) {
  return (
    <span
      className={cn(
        'inline-flex items-center gap-1 rounded-full border px-2.5 py-0.5 text-xs font-semibold tracking-wide',
        VARIANT_CLASSES[variant],
        className,
      )}
      {...rest}
    />
  );
}
