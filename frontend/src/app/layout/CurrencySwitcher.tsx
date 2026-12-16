import { motion } from 'motion/react';
import { CURRENCY_LIST, useCurrency } from '@/shared/config/currency';
import { cn } from '@/shared/lib/cn';

export interface CurrencySwitcherProps {
  layoutId?: string;
  className?: string;
}

export function CurrencySwitcher({
  layoutId = 'currency-pill',
  className,
}: CurrencySwitcherProps) {
  const { currency, setCurrency } = useCurrency();

  return (
    <div
      role="group"
      aria-label="Выбор валюты"
      className={cn(
        'inline-flex items-center rounded-lg border border-white/10 bg-obsidian-900 p-0.5',
        className,
      )}
    >
      {CURRENCY_LIST.map((item) => {
        const isActive = item.code === currency;
        return (
          <button
            key={item.code}
            type="button"
            onClick={() => setCurrency(item.code)}
            className={cn(
              'relative cursor-pointer rounded-md px-2.5 py-1 text-[11px] font-bold tracking-wider transition-colors',
              isActive ? 'text-gold-300' : 'text-zinc-400 hover:text-white',
            )}
          >
            {isActive && (
              <motion.span
                layoutId={layoutId}
                transition={{ type: 'spring', stiffness: 520, damping: 38 }}
                className="absolute inset-0 rounded-md border border-gold-400/35 bg-gold-400/15"
              />
            )}
            <span className="relative z-10">{item.label}</span>
          </button>
        );
      })}
    </div>
  );
}
