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
        'inline-flex items-center rounded-xl border border-white/10 bg-obsidian-900/90 p-0.5',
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
              'relative cursor-pointer rounded-lg px-2.5 py-1 text-xs font-bold tracking-wide transition-colors',
              isActive ? 'text-obsidian-950' : 'text-zinc-400 hover:text-white',
            )}
          >
            {isActive && (
              <motion.span
                layoutId={layoutId}
                transition={{ type: 'spring', stiffness: 500, damping: 36 }}
                className="absolute inset-0 rounded-lg bg-gradient-to-r from-gold-400 to-ember-400"
              />
            )}
            <span className="relative z-10">{item.label}</span>
          </button>
        );
      })}
    </div>
  );
}
