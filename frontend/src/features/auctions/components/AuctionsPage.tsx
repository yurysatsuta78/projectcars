import { useCallback, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { AnimatePresence, motion } from 'motion/react';
import {
  CalendarClock,
  CheckCircle2,
  Flame,
  Gavel,
  ShieldCheck,
  SlidersHorizontal,
} from 'lucide-react';
import { DEFAULT_CAR_OPTIONS, type CarOptionKey } from '@/shared/config/carConstants';
import { cn } from '@/shared/lib/cn';
import { useTheme } from '@/shared/config/themeContext';
import { formatNumber } from '@/shared/lib/formatters';
import {
  Button,
  Card,
  CarCardSkeleton,
  Drawer,
  EmptyState,
  Pagination,
  Select,
  Tabs,
} from '@/shared/ui';
import { QuickVehicleSelector } from '@/features/catalog/components/QuickVehicleSelector';
import { CarFiltersPanel } from '@/features/listings/components/CarFiltersPanel';
import type { CarSearchCriteria } from '@/features/listings/types/carTypes';
import { useAuctionLots } from '@/features/auctions/hooks/useAuctionQueries';
import { useAuctionHub } from '@/features/auctions/hooks/useAuctionHub';
import { AuctionCard } from '@/features/auctions/components/AuctionCard';
import type { AuctionFeedTab, AuctionLotsFilter } from '@/features/auctions/types/auctionTypes';

const CAR_OPTION_KEYS = Object.keys(DEFAULT_CAR_OPTIONS) as CarOptionKey[];
const BRAND_SCROLL_DURATION_MS = 240;

function formatActiveLotsBadge(count: number): string {
  const mod10 = count % 10;
  const mod100 = count % 100;
  if (mod10 === 1 && mod100 !== 11) return `${formatNumber(count)} активный лот`;
  if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) {
    return `${formatNumber(count)} активных лота`;
  }
  return `${formatNumber(count)} активных лотов`;
}

function smoothScrollToTop(durationMs = BRAND_SCROLL_DURATION_MS) {
  const startY = window.scrollY;
  if (startY <= 0) return;

  const startTime = performance.now();

  function step(now: number) {
    const elapsed = now - startTime;
    const progress = Math.min(elapsed / durationMs, 1);
    const eased = 1 - Math.pow(1 - progress, 3);
    const nextY = Math.round(startY * (1 - eased));
    window.scrollTo({ top: nextY, behavior: 'instant' });
    if (progress < 1) {
      window.requestAnimationFrame(step);
    }
  }

  window.requestAnimationFrame(step);
}

const SORT_OPTIONS = [
  { value: 'ending_soon', label: 'Скоро завершатся' },
  { value: 'newest', label: 'Сначала новые' },
  { value: 'price_asc', label: 'Сначала дешевле' },
  { value: 'price_desc', label: 'Сначала дороже' },
  { value: 'bids_desc', label: 'Больше ставок' },
];

export function AuctionsPage() {
  const { themeConfig } = useTheme();
  const [tab, setTab] = useState<AuctionFeedTab>('active');
  const [criteria, setCriteria] = useState<CarSearchCriteria>({});
  const [sortBy, setSortBy] = useState<AuctionLotsFilter['sortBy']>('ending_soon');
  const [noReserveOnly, setNoReserveOnly] = useState(false);
  const [vinVerifiedOnly, setVinVerifiedOnly] = useState(false);
  const [page, setPage] = useState(1);
  const [mobileFiltersOpen, setMobileFiltersOpen] = useState(false);

  useAuctionHub({ joinFeed: true });

  const handleCriteriaChange = useCallback((patch: Partial<CarSearchCriteria>) => {
    setCriteria((prev) => ({ ...prev, ...patch }));
    setPage(1);
  }, []);

  const handleResetFilters = useCallback(() => {
    setCriteria({});
    setNoReserveOnly(false);
    setVinVerifiedOnly(false);
    setPage(1);
  }, []);

  const selectedOptions = useMemo(
    () => CAR_OPTION_KEYS.filter((key) => Boolean(criteria[key])),
    [criteria],
  );

  const filter = useMemo<AuctionLotsFilter>(
    () => ({
      tab,
      brandId: criteria.brandId,
      modelId: criteria.modelId,
      generationId: criteria.generationId,
      regionId: criteria.regionId,
      cityId: criteria.cityId,
      minYear: criteria.minYear,
      maxYear: criteria.maxYear,
      minCurrentPrice: criteria.minPrice,
      maxCurrentPrice: criteria.maxPrice,
      maxMileage: criteria.maxMileage,
      minEngineVolume: criteria.minEngineVolume,
      maxEngineVolume: criteria.maxEngineVolume,
      transmissionType: criteria.transmissionType,
      bodyType: criteria.bodyType,
      engineType: criteria.engineType,
      driveTrain: criteria.driveTrain,
      color: criteria.color,
      carState: criteria.carState,
      options: selectedOptions.length > 0 ? selectedOptions : undefined,
      noReserveOnly: noReserveOnly || undefined,
      vinVerifiedOnly: vinVerifiedOnly || undefined,
      search: criteria.searchText,
      sortBy,
      page,
      pageSize: 12,
    }),
    [tab, criteria, selectedOptions, noReserveOnly, vinVerifiedOnly, sortBy, page],
  );

  const lotsQuery = useAuctionLots(filter);
  const activeLotsCountQuery = useAuctionLots({ tab: 'active', page: 1, pageSize: 1 });

  const totalFound = lotsQuery.data?.totalCount ?? 0;
  const totalActiveLots = activeLotsCountQuery.data?.totalCount;
  const lots = lotsQuery.data?.items ?? [];
  const lotsListKey = lots.map((l) => l.id).join(',');

  const criteriaFiltersCount = useMemo(() => {
    const scalarFields = [
      criteria.brandId,
      criteria.modelId,
      criteria.generationId,
      criteria.regionId,
      criteria.cityId,
      criteria.minPrice,
      criteria.maxPrice,
      criteria.minYear,
      criteria.maxYear,
      criteria.maxMileage,
      criteria.minEngineVolume,
      criteria.maxEngineVolume,
      criteria.transmissionType,
      criteria.bodyType,
      criteria.engineType,
      criteria.driveTrain,
      criteria.color,
      criteria.carState,
      criteria.searchText?.trim() || undefined,
    ].filter((v) => v !== undefined && v !== '').length;

    return scalarFields + selectedOptions.length;
  }, [criteria, selectedOptions]);

  const activeFiltersCount =
    criteriaFiltersCount + (noReserveOnly ? 1 : 0) + (vinVerifiedOnly ? 1 : 0);

  function handleTabChange(nextTab: AuctionFeedTab) {
    setTab(nextTab);
    setPage(1);
  }

  return (
    <div className="[overflow-anchor:none]">
      {/* Hero matching CatalogHero 1:1 — collapses when any catalog/sidebar filter is selected */}
      <AnimatePresence initial={false}>
        {criteriaFiltersCount === 0 && (
          <motion.div
            key="auctions-hero"
            initial={{ opacity: 0, height: 0 }}
            animate={{ opacity: 1, height: 'auto' }}
            exit={{ opacity: 0, height: 0 }}
            transition={{ duration: 0.22, ease: [0.22, 1, 0.36, 1] }}
            className="overflow-hidden"
          >
            <div className="pb-3 sm:pb-4">
              <section className="surface-card relative overflow-hidden rounded-2xl shadow-2xl shadow-black/40">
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

                <div className="relative z-10 flex min-h-[136px] flex-col justify-start gap-1.5 px-4 py-3.5 sm:min-h-[172px] sm:gap-2.5 sm:px-7 sm:py-5 lg:min-h-[204px] lg:max-w-[54%] lg:py-6">
                  {totalActiveLots !== undefined && (
                    <div className="hidden w-fit items-center gap-2 rounded-full border border-white/10 bg-obsidian-950/70 px-2.5 py-0.5 text-[11px] font-medium text-zinc-300 sm:inline-flex">
                      <span className="h-1.5 w-1.5 rounded-full bg-gold-400" />
                      <span>{formatActiveLotsBadge(totalActiveLots)}</span>
                    </div>
                  )}

                  <div className="space-y-1 sm:space-y-1.5">
                    <h1 className="text-xl leading-snug font-extrabold tracking-tight text-white sm:text-2xl lg:text-[30px] lg:leading-[1.15]">
                      Автоаукцион <span className="text-gold-gradient">в реальном времени</span>
                    </h1>
                    <p className="max-w-md text-xs leading-relaxed text-zinc-400 sm:text-[13px]">
                      Прозрачные торги с антиснайпингом, проверкой VIN и пересчётом ставок в USD, BYN и RUB.
                    </p>
                  </div>
                </div>
              </section>
            </div>
          </motion.div>
        )}
      </AnimatePresence>

      {/* Quick brand / model / generation picker matching CatalogPage */}
      <QuickVehicleSelector
        selectedBrandId={criteria.brandId}
        selectedModelId={criteria.modelId}
        selectedGenerationId={criteria.generationId}
        onSelectBrand={(brandId) => {
          handleCriteriaChange({ brandId, modelId: undefined, generationId: undefined });
          if (brandId) {
            smoothScrollToTop();
          }
        }}
        onSelectModel={(modelId) =>
          handleCriteriaChange({ modelId, generationId: undefined })
        }
        onSelectGeneration={(generationId) => handleCriteriaChange({ generationId })}
      />

      {/* 12-column CatalogPage layout: sticky left filters + clean unboxed toolbar & grid */}
      <div className="mt-3 grid grid-cols-1 gap-6 sm:mt-4 lg:grid-cols-12">
        <aside className="hidden lg:col-span-3 lg:block">
          <Card className="sticky top-20 max-h-[calc(100vh-6rem)] overflow-y-auto overscroll-contain p-4">
            <CarFiltersPanel
              criteria={criteria}
              onChange={handleCriteriaChange}
              onReset={handleResetFilters}
              activeCount={criteriaFiltersCount}
            />
          </Card>
        </aside>

        <section className="space-y-4 lg:col-span-9">
          <div className="flex flex-col gap-3 sm:flex-row sm:flex-wrap sm:items-center sm:justify-between">
            <div className="flex flex-wrap items-center gap-2">
              <Tabs
                layoutId="auction-feed-tabs"
                value={tab}
                onChange={handleTabChange}
                options={[
                  { value: 'active', label: 'Активные', icon: <Flame className="h-4 w-4" /> },
                  { value: 'scheduled', label: 'Скоро', icon: <CalendarClock className="h-4 w-4" /> },
                  { value: 'completed', label: 'Завершённые', icon: <CheckCircle2 className="h-4 w-4" /> },
                ]}
              />

              <button
                type="button"
                aria-pressed={noReserveOnly}
                onClick={() => {
                  setNoReserveOnly((prev) => !prev);
                  setPage(1);
                }}
                className={cn(
                  'inline-flex h-9 cursor-pointer items-center gap-1.5 rounded-lg border px-2.5 text-xs font-semibold transition-colors',
                  noReserveOnly
                    ? 'border-ember-500/80 bg-ember-500/15 text-gold-200'
                    : 'border-white/10 bg-obsidian-900/80 text-zinc-400 hover:border-white/20 hover:text-zinc-200',
                )}
              >
                Без резерва
              </button>

              <button
                type="button"
                aria-pressed={vinVerifiedOnly}
                onClick={() => {
                  setVinVerifiedOnly((prev) => !prev);
                  setPage(1);
                }}
                className={cn(
                  'inline-flex h-9 cursor-pointer items-center gap-1.5 rounded-lg border px-2.5 text-xs font-semibold transition-colors',
                  vinVerifiedOnly
                    ? 'border-ember-500/80 bg-ember-500/15 text-gold-200'
                    : 'border-white/10 bg-obsidian-900/80 text-zinc-400 hover:border-white/20 hover:text-zinc-200',
                )}
              >
                <ShieldCheck className="h-3.5 w-3.5 shrink-0" />
                <span className="leading-none">VIN</span>
              </button>
            </div>

            <div className="flex items-center gap-2 sm:justify-end">
              <Button
                variant="secondary"
                size="sm"
                className="h-9 shrink-0 whitespace-nowrap lg:hidden"
                leftIcon={<SlidersHorizontal className="h-3.5 w-3.5 text-ember-400" />}
                onClick={() => setMobileFiltersOpen(true)}
              >
                Фильтры{criteriaFiltersCount > 0 ? ` (${criteriaFiltersCount})` : ''}
              </Button>
              <div className="flex-1 sm:w-48 sm:flex-none">
                <Select
                  aria-label="Сортировка"
                  value={sortBy ?? 'ending_soon'}
                  onChange={(e) => setSortBy(e.target.value as AuctionLotsFilter['sortBy'])}
                  options={SORT_OPTIONS}
                  className="h-9 rounded-lg text-xs"
                />
              </div>
            </div>
          </div>

          {lotsQuery.isPending ? (
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-3">
              {Array.from({ length: 6 }).map((_, idx) => (
                <CarCardSkeleton key={idx} />
              ))}
            </div>
          ) : lots.length === 0 ? (
            <EmptyState
              icon={<Gavel className="h-7 w-7" />}
              title="Лотов пока нет"
              description={
                activeFiltersCount > 0
                  ? 'По выбранным фильтрам ничего не найдено. Попробуйте сбросить условия.'
                  : 'В этом разделе пока нет лотов — выставите свой автомобиль на торги.'
              }
              action={
                activeFiltersCount > 0 ? (
                  <Button variant="gold-outline" onClick={handleResetFilters}>
                    Сбросить фильтры
                  </Button>
                ) : (
                  <Link to="/auctions/new">
                    <Button variant="primary">Выставить авто на аукцион</Button>
                  </Link>
                )
              }
            />
          ) : (
            <>
              <AnimatePresence mode="wait" initial={false}>
                <motion.div
                  key={lotsListKey}
                  initial={{ opacity: 0, y: 6 }}
                  animate={{ opacity: 1, y: 0 }}
                  exit={{ opacity: 0, y: -4 }}
                  transition={{ duration: 0.18, ease: [0.22, 1, 0.36, 1] }}
                  className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-3"
                >
                  {lots.map((lot) => (
                    <AuctionCard key={lot.id} lot={lot} showStatusBadge={tab === 'completed'} />
                  ))}
                </motion.div>
              </AnimatePresence>

              {lotsQuery.data && lotsQuery.data.totalPages > 1 && (
                <Pagination
                  page={page}
                  totalPages={lotsQuery.data.totalPages}
                  onPageChange={setPage}
                  className="pt-2"
                />
              )}
            </>
          )}
        </section>
      </div>

      <Drawer
        open={mobileFiltersOpen}
        onClose={() => setMobileFiltersOpen(false)}
        title="Фильтры аукциона"
        side="left"
        footer={
          <Button className="w-full" onClick={() => setMobileFiltersOpen(false)}>
            Показать лоты · {formatNumber(totalFound)}
          </Button>
        }
      >
        <CarFiltersPanel
          criteria={criteria}
          onChange={handleCriteriaChange}
          onReset={handleResetFilters}
          activeCount={criteriaFiltersCount}
        />
      </Drawer>
    </div>
  );
}
