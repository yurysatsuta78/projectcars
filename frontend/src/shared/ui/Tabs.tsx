import type { ReactNode } from 'react';
import { motion } from 'motion/react';
import { cn } from '@/shared/lib/cn';

export interface TabOption<T extends string> {
  value: T;
  label: string;
  icon?: ReactNode;
  badge?: number;
}

export interface TabsProps<T extends string> {
  value: T;
  onChange: (next: T) => void;
  options: ReadonlyArray<TabOption<T>>;
  layoutId: string;
  className?: string;
}

export function Tabs<T extends string>({
  value,
  onChange,
  options,
  layoutId,
  className,
}: TabsProps<T>) {
  return (
    <div
      role="tablist"
      className={cn(
        'inline-flex flex-wrap items-center gap-1 rounded-xl border border-white/10 bg-obsidian-900/90 p-1',
        className,
      )}
    >
      {options.map((tab) => {
        const isActive = tab.value === value;
        return (
          <button
            key={tab.value}
            type="button"
            role="tab"
            aria-selected={isActive}
            onClick={() => onChange(tab.value)}
            className={cn(
              'relative flex cursor-pointer items-center gap-2 rounded-lg px-3.5 py-2 text-sm font-semibold transition-colors',
              isActive ? 'text-white' : 'text-zinc-400 hover:text-zinc-200',
            )}
          >
            {isActive && (
              <motion.span
                layoutId={layoutId}
                transition={{ type: 'spring', stiffness: 450, damping: 35 }}
                className="absolute inset-0 rounded-lg border border-ember-400/35 bg-gradient-to-r from-ember-500/25 to-gold-400/15"
              />
            )}
            <span className="relative z-10 flex items-center gap-2">
              {tab.icon}
              {tab.label}
              {tab.badge !== undefined && (
                <span className="rounded-full bg-white/10 px-1.5 py-0.5 text-xs text-gold-300">
                  {tab.badge}
                </span>
              )}
            </span>
          </button>
        );
      })}
    </div>
  );
}
