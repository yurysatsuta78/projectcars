import { motion } from 'motion/react';
import { CURRENCY_LIST, useCurrency } from '@/shared/config/currency';
import { cn } from '@/shared/lib/cn';

export interface CurrencySwitcherProps {
  layoutId?: string;
  className?: string;
}

export function CurrencySwitcher({ className }: CurrencySwitcherProps) {
  const { currency, setCurrency } = useCurrency();
  const activeIndex = Math.max(
    0,
    CURRENCY_LIST.findIndex((item) => item.code === currency),
  );

  return (
    <div
      role="group"
      aria-label="Выбор валюты"
      className={cn(
        'relative inline-grid grid-cols-3 items-center rounded-lg border border-white/10 bg-obsidian-900 p-0.5',
        className,
      )}
    >
      <div className="pointer-events-none absolute inset-0.5">
        <motion.span
          aria-hidden="true"
          initial={false}
          animate={{ x: `${activeIndex * 100}%` }}
          transition={{ type: 'spring', stiffness: 520, damping: 38 }}
          className="block h-full w-1/3 rounded-md border border-gold-400/35 bg-gold-400/15"
        />
      </div>

      {CURRENCY_LIST.map((item) => {
        const isActive = item.code === currency;
        return (
          <button
            key={item.code}
            type="button"
            onClick={() => setCurrency(item.code)}
            className={cn(
              'relative z-10 cursor-pointer rounded-md px-2.5 py-1 text-center text-[11px] font-bold tracking-wider transition-colors',
              isActive ? 'text-gold-300' : 'text-zinc-400 hover:text-white',
            )}
          >
            {item.label}
          </button>
        );
      })}
    </div>
  );
}
