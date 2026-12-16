import { ArrowDown, SlidersHorizontal, Sparkles } from 'lucide-react';
import { formatNumber } from '@/shared/lib/formatters';
import { Button } from '@/shared/ui';

export interface CatalogHeroProps {
  activeCount?: number;
  activeFiltersCount: number;
  onScrollToCatalog: () => void;
  onOpenMobileFilters: () => void;
}

export function CatalogHero({
  activeCount,
  activeFiltersCount,
  onScrollToCatalog,
  onOpenMobileFilters,
}: CatalogHeroProps) {
  return (
    <section className="relative overflow-hidden rounded-2xl border border-white/10 bg-[#0b0d13] shadow-2xl shadow-black/50">
      {/* Studio car backdrop */}
      <div className="pointer-events-none absolute inset-0 hidden overflow-hidden md:block">
        <img
          src="/hero-car.jpg"
          alt=""
          aria-hidden="true"
          className="h-full w-full object-cover object-[85%_55%] opacity-95"
        />
        <div
          className="absolute inset-0"
          style={{
            background:
              'linear-gradient(90deg, #0b0d13 0%, rgba(11,13,19,0.94) 36%, rgba(11,13,19,0.52) 56%, rgba(11,13,19,0.08) 78%, rgba(11,13,19,0.35) 100%)',
          }}
        />
        <div
          className="absolute inset-0"
          style={{
            background:
              'linear-gradient(180deg, rgba(11,13,19,0.35) 0%, transparent 25%, transparent 78%, rgba(11,13,19,0.75) 100%)',
          }}
        />
      </div>

      {/* Subtle ambient warmth on left */}
      <div className="pointer-events-none absolute -top-24 -left-24 h-64 w-64 rounded-full bg-ember-500/10 blur-3xl" />

      <div className="relative z-10 flex flex-col justify-center gap-4 px-6 py-7 sm:px-8 sm:py-9 lg:max-w-[54%] lg:py-10">
        <div className="inline-flex w-fit items-center gap-1.5 rounded-full border border-gold-400/25 bg-gold-400/10 px-3 py-1 text-xs font-semibold text-gold-300">
          <Sparkles className="h-3.5 w-3.5 text-gold-400" />
          <span>
            {activeCount !== undefined
              ? `${formatNumber(activeCount)} активных объявлений`
              : 'Проверенный автокаталог'}
          </span>
        </div>

        <div className="space-y-2.5">
          <h1 className="text-2xl font-extrabold tracking-tight text-white sm:text-3xl lg:text-[36px] lg:leading-[1.15]">
            Точный подбор авто <span className="text-gold-gradient">по вашим параметрам</span>
          </h1>
          <p className="max-w-md text-sm leading-relaxed text-zinc-400">
            Гибкий подбор по характеристикам, комплектации и локации с мгновенным пересчётом цен в USD, BYN и RUB.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-3 pt-1">
          <Button
            size="md"
            leftIcon={<ArrowDown className="h-4 w-4" />}
            onClick={onScrollToCatalog}
          >
            Найти автомобиль
          </Button>
          <Button
            variant="secondary"
            size="md"
            className="lg:hidden"
            leftIcon={<SlidersHorizontal className="h-4 w-4 text-ember-400" />}
            onClick={onOpenMobileFilters}
          >
            Фильтры {activeFiltersCount > 0 ? `(${activeFiltersCount})` : ''}
          </Button>
        </div>
      </div>
    </section>
  );
}
