import { ArrowDown } from 'lucide-react';
import { formatNumber } from '@/shared/lib/formatters';
import { Button } from '@/shared/ui';

export interface CatalogHeroProps {
  activeCount?: number;
  activeFiltersCount?: number;
  onScrollToCatalog: () => void;
  onOpenMobileFilters?: () => void;
}

export function CatalogHero({
  activeCount,
  onScrollToCatalog,
}: CatalogHeroProps) {
  return (
    <section className="surface-card relative overflow-hidden rounded-2xl shadow-2xl shadow-black/40">
      {/* Studio car backdrop */}
      <div className="pointer-events-none absolute inset-0 overflow-hidden">
        <img
          src="/hero-car.jpg"
          alt=""
          aria-hidden="true"
          className="h-full w-full object-cover object-[75%_55%] opacity-25 md:object-[85%_55%] md:opacity-95"
        />
        <div
          className="absolute inset-0 md:hidden"
          style={{
            background:
              'linear-gradient(180deg, rgba(16,19,28,0.72) 0%, rgba(16,19,28,0.88) 65%, rgba(16,19,28,0.98) 100%)',
          }}
        />
        <div
          className="absolute inset-0 hidden md:block"
          style={{
            background:
              'linear-gradient(90deg, #10131c 0%, rgba(16,19,28,0.95) 36%, rgba(16,19,28,0.52) 56%, rgba(16,19,28,0.08) 78%, rgba(16,19,28,0.35) 100%)',
          }}
        />
        <div
          className="absolute inset-0"
          style={{
            background:
              'linear-gradient(180deg, rgba(16,19,28,0.3) 0%, transparent 25%, transparent 78%, rgba(16,19,28,0.75) 100%)',
          }}
        />
      </div>

      <div className="relative z-10 flex flex-col justify-center gap-1.5 px-4 py-3.5 sm:gap-4 sm:px-8 sm:py-9 lg:max-w-[54%] lg:py-10">
        {activeCount !== undefined && (
          <div className="hidden w-fit items-center gap-2 rounded-full border border-white/10 bg-obsidian-950/70 px-3 py-1 text-xs font-medium text-zinc-300 sm:inline-flex">
            <span className="h-1.5 w-1.5 rounded-full bg-gold-400" />
            <span>{formatNumber(activeCount)} активных объявлений</span>
          </div>
        )}

        <div className="space-y-1.5 sm:space-y-2.5">
          <h1 className="text-xl leading-snug font-extrabold tracking-tight text-white sm:text-3xl lg:text-[36px] lg:leading-[1.15]">
            Точный подбор авто <span className="text-gold-gradient">по вашим параметрам</span>
          </h1>
          <p className="max-w-md text-xs leading-relaxed text-zinc-400 sm:text-sm">
            Подбор по характеристикам и локации с мгновенным пересчётом в USD, BYN и RUB.
          </p>
        </div>

        <div className="hidden pt-1 sm:block">
          <Button
            size="md"
            className="whitespace-nowrap"
            leftIcon={<ArrowDown className="h-4 w-4 shrink-0" />}
            onClick={onScrollToCatalog}
          >
            Найти автомобиль
          </Button>
        </div>
      </div>
    </section>
  );
}
