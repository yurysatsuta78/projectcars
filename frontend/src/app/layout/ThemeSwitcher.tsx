import { useEffect, useRef, useState } from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { Check, Palette } from 'lucide-react';
import { THEMES, useTheme } from '@/shared/config/themeContext';
import { cn } from '@/shared/lib/cn';

export interface ThemeSwitcherProps {
  className?: string;
  /** 'popover' for compact desktop header, 'inline' for mobile drawer */
  variant?: 'popover' | 'inline';
}

export function ThemeSwitcher({
  className,
  variant = 'popover',
}: ThemeSwitcherProps) {
  const { theme, themeConfig, setTheme } = useTheme();
  const [open, setOpen] = useState(false);
  const containerRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!open) return;
    function handleOutside(e: MouseEvent) {
      if (containerRef.current && !containerRef.current.contains(e.target as Node)) {
        setOpen(false);
      }
    }
    function handleKey(e: KeyboardEvent) {
      if (e.key === 'Escape') setOpen(false);
    }
    document.addEventListener('mousedown', handleOutside);
    document.addEventListener('keydown', handleKey);
    return () => {
      document.removeEventListener('mousedown', handleOutside);
      document.removeEventListener('keydown', handleKey);
    };
  }, [open]);

  if (variant === 'inline') {
    return (
      <div
        role="radiogroup"
        aria-label="Цветовая тема"
        className={cn('grid grid-cols-2 gap-1.5', className)}
      >
        {THEMES.map((item) => {
          const active = item.id === theme;
          return (
            <button
              key={item.id}
              type="button"
              role="radio"
              aria-checked={active}
              onClick={() => setTheme(item.id)}
              className={cn(
                'flex cursor-pointer items-center gap-2 rounded-lg border px-2.5 py-1.5 text-xs font-semibold transition-colors',
                active
                  ? 'border-gold-400/50 bg-ember-500/15 text-white'
                  : 'border-white/8 bg-obsidian-950/70 text-zinc-400 hover:border-white/20 hover:text-zinc-200',
              )}
            >
              <span
                className="h-2.5 w-2.5 shrink-0 rounded-full"
                style={{ backgroundColor: item.swatch }}
              />
              <span className="truncate">{item.label}</span>
            </button>
          );
        })}
      </div>
    );
  }

  return (
    <div ref={containerRef} className={cn('relative', className)}>
      <button
        type="button"
        onClick={() => setOpen((prev) => !prev)}
        aria-expanded={open}
        aria-haspopup="menu"
        aria-label={`Цветовая тема: ${themeConfig.label}`}
        title={`Тема: ${themeConfig.label}`}
        className={cn(
          'inline-flex h-8 cursor-pointer items-center gap-1.5 rounded-lg border px-2.5 text-xs font-semibold transition-colors',
          open
            ? 'border-gold-400/40 bg-obsidian-850 text-white'
            : 'border-white/10 bg-obsidian-900/90 text-zinc-300 hover:border-white/20 hover:text-white',
        )}
      >
        <Palette className="h-3.5 w-3.5 text-gold-400" />
        <span
          className="h-2 w-2 rounded-full"
          style={{ backgroundColor: themeConfig.swatch }}
        />
      </button>

      <AnimatePresence>
        {open && (
          <motion.div
            role="menu"
            initial={{ opacity: 0, y: 6, scale: 0.96 }}
            animate={{ opacity: 1, y: 0, scale: 1 }}
            exit={{ opacity: 0, y: 4, scale: 0.96 }}
            transition={{ duration: 0.16, ease: 'easeOut' }}
            className="absolute right-0 mt-2 w-40 origin-top-right rounded-xl border border-white/12 bg-obsidian-900/95 p-1.5 shadow-2xl shadow-black/70 backdrop-blur-xl"
          >
            <p className="px-2 py-1 text-[10px] font-bold tracking-wider text-zinc-500 uppercase">
              Тема оформления
            </p>
            {THEMES.map((item) => {
              const active = item.id === theme;
              return (
                <button
                  key={item.id}
                  type="button"
                  role="menuitemradio"
                  aria-checked={active}
                  onClick={() => {
                    setTheme(item.id);
                    setOpen(false);
                  }}
                  className={cn(
                    'flex w-full cursor-pointer items-center justify-between rounded-lg px-2 py-1.5 text-xs font-medium transition-colors',
                    active
                      ? 'bg-ember-500/15 text-white'
                      : 'text-zinc-300 hover:bg-white/6 hover:text-white',
                  )}
                >
                  <span className="flex items-center gap-2">
                    <span
                      className="h-2.5 w-2.5 rounded-full"
                      style={{
                        backgroundColor: item.swatch,
                        boxShadow: active ? `0 0 8px ${item.swatch}99` : undefined,
                      }}
                    />
                    <span>{item.label}</span>
                  </span>
                  {active && <Check className="h-3.5 w-3.5 text-gold-400" />}
                </button>
              );
            })}
          </motion.div>
        )}
      </AnimatePresence>
    </div>
  );
}
