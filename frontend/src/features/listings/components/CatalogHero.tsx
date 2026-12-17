import { AnimatePresence, motion } from 'motion/react';
import { useTheme } from '@/shared/config/theme';
import { formatNumber } from '@/shared/lib/formatters';

export interface CatalogHeroProps {
  activeCount?: number;
  activeFiltersCount?: number;
  onScrollToCatalog?: () => void;
  onOpenMobileFilters?: () => void;
}

export function CatalogHero({ activeCount }: CatalogHeroProps) {
  const { themeConfig } = useTheme();

  return (
    <section className="surface-card relative overflow-hidden rounded-2xl shadow-2xl shadow-black/40">
      {/* Studio car backdrop */}
      <div className="pointer-events-none absolute inset-0 overflow-hidden bg-[#10131c]">
        <div
          className="absolute inset-0 opacity-25 md:inset-y-0 md:right-0 md:left-auto md:w-[58%] md:opacity-95"
          style={{
            WebkitMaskImage:
              'linear-gradient(to right, transparent 0%, rgba(0,0,0,0.45) 26%, black 52%, black 90%, rgba(0,0,0,0.65) 100%)',
            maskImage:
              'linear-gradient(to right, transparent 0%, rgba(0,0,0,0.45) 26%, black 52%, black 90%, rgba(0,0,0,0.65) 100%)',
          }}
        >
          <AnimatePresence mode="sync" initial={false}>
            <motion.img
              key={themeConfig.id}
              src={themeConfig.heroImage}
              alt=""
              aria-hidden="true"
              initial={{ opacity: 0, scale: 1.03 }}
              animate={{ opacity: 1, scale: 1 }}
              exit={{ opacity: 0 }}
              transition={{ duration: 0.45, ease: 'easeInOut' }}
              className="absolute inset-0 h-full w-full object-cover object-[65%_58%]"
            />
          </AnimatePresence>
        </div>
        <div
          className="absolute inset-0 md:hidden"
          style={{
            background:
              'linear-gradient(180deg, rgba(16,19,28,0.72) 0%, rgba(16,19,28,0.88) 65%, rgba(16,19,28,0.98) 100%)',
          }}
        />
        <div
          className="absolute inset-0"
          style={{
            background:
              'linear-gradient(180deg, rgba(16,19,28,0.3) 0%, transparent 18%, transparent 80%, rgba(16,19,28,0.65) 100%)',
          }}
        />
      </div>

      <div className="relative z-10 flex flex-col justify-center gap-1.5 px-4 py-3.5 sm:gap-2.5 sm:px-7 sm:py-5 lg:max-w-[54%] lg:py-6">
        {activeCount !== undefined && (
          <div className="hidden w-fit items-center gap-2 rounded-full border border-white/10 bg-obsidian-950/70 px-2.5 py-0.5 text-[11px] font-medium text-zinc-300 sm:inline-flex">
            <span className="h-1.5 w-1.5 rounded-full bg-gold-400" />
            <span>{formatNumber(activeCount)} активных объявлений</span>
          </div>
        )}

        <div className="space-y-1 sm:space-y-1.5">
          <h1 className="text-xl leading-snug font-extrabold tracking-tight text-white sm:text-2xl lg:text-[30px] lg:leading-[1.15]">
            Точный подбор авто <span className="text-gold-gradient">по вашим параметрам</span>
          </h1>
          <p className="max-w-md text-xs leading-relaxed text-zinc-400 sm:text-[13px]">
            Подбор по характеристикам и локации с мгновенным пересчётом в USD, BYN и RUB.
          </p>
        </div>
      </div>
    </section>
  );
}
