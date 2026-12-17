import { useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { AnimatePresence, motion } from 'motion/react';
import { CarFront, LayoutGrid, List, SlidersHorizontal } from 'lucide-react';
import { CAR_SORT_BY, CAR_SORT_OPTIONS, type CarSortByValue } from '@/shared/config/carConstants';
import { isApiError } from '@/shared/api/errors';
import { cn } from '@/shared/lib/cn';
import { formatNumber } from '@/shared/lib/formatters';
import {
  Button,
  CarCardSkeleton,
  Card,
  Drawer,
  EmptyState,
  Pagination,
  Select,
} from '@/shared/ui';
import { QuickVehicleSelector } from '@/features/catalog/components/QuickVehicleSelector';
import { useBrands, useGenerations, useModels } from '@/features/catalog/hooks/useCatalogQueries';
import { useFavouriteIds, useToggleFavourite } from '@/features/favourites/hooks/useFavourites';
import { CarCard, type CarCardViewMode } from '@/features/listings/components/CarCard';
import { CarFiltersPanel } from '@/features/listings/components/CarFiltersPanel';
import { CatalogHero } from '@/features/listings/components/CatalogHero';
import { useActiveCarsCount, useSearchCars } from '@/features/listings/hooks/useCarsQueries';
import type { CarSearchCriteria } from '@/features/listings/types/carTypes';
import {
  countActiveFilters,
  DEFAULT_PAGE_SIZE,
  parseSearchCriteriaFromUrl,
  serializeCriteriaToUrl,
} from '@/features/listings/utils/searchParams';

export function CatalogPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const [mobileFiltersOpen, setMobileFiltersOpen] = useState(false);
  const [viewMode, setViewMode] = useState<CarCardViewMode>('grid');

  const criteria = useMemo(() => parseSearchCriteriaFromUrl(searchParams), [searchParams]);
  const activeFiltersCount = useMemo(() => countActiveFilters(criteria), [criteria]);

  const countQuery = useActiveCarsCount();
  const carsQuery = useSearchCars(criteria);
  const favouriteIds = useFavouriteIds();
  const toggleFavourite = useToggleFavourite();

  const brandsQuery = useBrands();
  const modelsQuery = useModels(criteria.brandId, Boolean(criteria.brandId));
  const generationsQuery = useGenerations(criteria.modelId, Boolean(criteria.modelId));

  const selectionLabel = useMemo(() => {
    const brandName = brandsQuery.data?.find((b) => b.id === criteria.brandId)?.name;
    const modelName = modelsQuery.data?.find((m) => m.id === criteria.modelId)?.name;
    const genName = generationsQuery.data?.find((g) => g.id === criteria.generationId)?.name;
    return [brandName, modelName, genName].filter(Boolean).join(' ');
  }, [
    brandsQuery.data,
    modelsQuery.data,
    generationsQuery.data,
    criteria.brandId,
    criteria.modelId,
    criteria.generationId,
  ]);

  function updateCriteria(patch: Partial<CarSearchCriteria>, resetPage = true) {
    const next: CarSearchCriteria = {
      ...criteria,
      ...patch,
      page: resetPage ? 1 : (patch.page ?? criteria.page ?? 1),
      pageSize: DEFAULT_PAGE_SIZE,
    };
    setSearchParams(serializeCriteriaToUrl(next), { replace: true });
  }

  function handleResetFilters() {
    setSearchParams(new URLSearchParams(), { replace: true });
  }

  function handlePageChange(nextPage: number) {
    updateCriteria({ page: nextPage }, false);
    document.getElementById('catalog-results')?.scrollIntoView({ behavior: 'smooth' });
  }

  function scrollToQuickSelect() {
    document.getElementById('catalog-quick-select')?.scrollIntoView({ behavior: 'smooth' });
  }

  const totalFound = carsQuery.data?.totalCount ?? 0;
  const cars = carsQuery.data?.items ?? [];
  const carsListKey = cars.map((car) => car.id).join(',');

  const [cachedBrandModelCounts, setCachedBrandModelCounts] = useState<{
    brandId?: string;
    counts: Record<string, number>;
  }>({ counts: {} });

  if (
    criteria.brandId &&
    !criteria.modelId &&
    !carsQuery.isFetching &&
    cars.length > 0 &&
    cachedBrandModelCounts.brandId !== criteria.brandId
  ) {
    const counts: Record<string, number> = {};
    for (const car of cars) {
      const key = car.modelName?.trim().toLowerCase();
      if (key) {
        counts[key] = (counts[key] ?? 0) + 1;
      }
    }
    setCachedBrandModelCounts({ brandId: criteria.brandId, counts });
  }

  const activeModelCounts =
    criteria.brandId && cachedBrandModelCounts.brandId === criteria.brandId
      ? cachedBrandModelCounts.counts
      : undefined;

  return (
    <div className="space-y-3 sm:space-y-4">
      <AnimatePresence initial={false}>
        {activeFiltersCount === 0 && (
          <motion.div
            key="catalog-hero"
            initial={{ opacity: 0, height: 0 }}
            animate={{ opacity: 1, height: 'auto' }}
            exit={{ opacity: 0, height: 0 }}
            transition={{ duration: 0.22, ease: [0.22, 1, 0.36, 1] }}
            className="overflow-hidden"
          >
            <CatalogHero
              activeCount={countQuery.data}
              onScrollToCatalog={scrollToQuickSelect}
            />
          </motion.div>
        )}
      </AnimatePresence>

      <QuickVehicleSelector
        selectedBrandId={criteria.brandId}
        selectedModelId={criteria.modelId}
        selectedGenerationId={criteria.generationId}
        activeModelCounts={activeModelCounts}
        onSelectBrand={(brandId) =>
          updateCriteria({ brandId, modelId: undefined, generationId: undefined })
        }
        onSelectModel={(modelId) => updateCriteria({ modelId, generationId: undefined })}
        onSelectGeneration={(generationId) => updateCriteria({ generationId })}
      />

      <div id="catalog-results" className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        <aside className="hidden lg:col-span-3 lg:block">
          <Card className="p-4">
            <CarFiltersPanel
              criteria={criteria}
              onChange={(patch) => updateCriteria(patch)}
              onReset={handleResetFilters}
              activeCount={activeFiltersCount}
            />
          </Card>
        </aside>

        <section className="space-y-4 lg:col-span-9">
          <div className="flex min-h-10 flex-col gap-2.5 sm:flex-row sm:flex-wrap sm:items-center sm:justify-between sm:gap-3">
            <div className="min-w-0">
              <p className="flex items-center gap-1 text-sm font-semibold text-zinc-300">
                <span>Найдено:</span>
                <span className="relative inline-flex h-5 min-w-[1.25rem] items-center justify-center overflow-hidden font-mono font-bold text-gold-400">
                  <AnimatePresence mode="popLayout" initial={false}>
                    <motion.span
                      key={carsQuery.isPending ? 'loading' : totalFound}
                      initial={{ y: -14, opacity: 0 }}
                      animate={{ y: 0, opacity: 1 }}
                      exit={{ y: 14, opacity: 0 }}
                      transition={{ type: 'spring', stiffness: 480, damping: 32 }}
                      className="inline-block"
                    >
                      {carsQuery.isPending ? '…' : formatNumber(totalFound)}
                    </motion.span>
                  </AnimatePresence>
                </span>
                {selectionLabel && (
                  <span className="truncate text-zinc-400"> · {selectionLabel}</span>
                )}
              </p>
            </div>

            <div className="flex w-full items-center gap-2 sm:w-auto sm:justify-end sm:gap-2.5">
              <Button
                variant="secondary"
                size="sm"
                className="h-9 shrink-0 whitespace-nowrap lg:hidden"
                leftIcon={<SlidersHorizontal className="h-3.5 w-3.5 shrink-0 text-ember-400" />}
                onClick={() => setMobileFiltersOpen(true)}
              >
                Фильтры{activeFiltersCount > 0 ? ` (${activeFiltersCount})` : ''}
              </Button>
              <div className="flex-1 sm:w-48 sm:flex-none">
                <Select
                  aria-label="Сортировка"
                  value={String(criteria.sortBy ?? CAR_SORT_BY.Newest)}
                  onChange={(e) =>
                    updateCriteria({ sortBy: Number(e.target.value) as CarSortByValue })
                  }
                  options={CAR_SORT_OPTIONS.map((opt) => ({
                    value: String(opt.value),
                    label: opt.label,
                  }))}
                  className="h-9 rounded-lg text-xs"
                />
              </div>

              <div
                role="group"
                aria-label="Вид отображения"
                className="hidden h-9 items-center rounded-lg border border-white/10 bg-obsidian-900 p-0.5 sm:inline-flex"
              >
                {(
                  [
                    { id: 'grid', label: 'Сетка', Icon: LayoutGrid },
                    { id: 'list', label: 'Список', Icon: List },
                  ] as const
                ).map(({ id, label, Icon }) => {
                  const active = viewMode === id;
                  return (
                    <button
                      key={id}
                      type="button"
                      onClick={() => setViewMode(id)}
                      className={cn(
                        'relative inline-flex h-full cursor-pointer items-center gap-1.5 rounded-md px-2.5 text-xs font-semibold transition-colors',
                        active ? 'text-white' : 'text-zinc-400 hover:text-zinc-200',
                      )}
                    >
                      {active && (
                        <motion.span
                          layoutId="catalog-view-mode"
                          transition={{ type: 'spring', stiffness: 520, damping: 38 }}
                          className="absolute inset-0 rounded-md bg-obsidian-700/90"
                        />
                      )}
                      <Icon className="relative z-10 h-3.5 w-3.5" />
                      <span className="relative z-10 hidden sm:inline">{label}</span>
                    </button>
                  );
                })}
              </div>
            </div>
          </div>

          {carsQuery.isError ? (
            <EmptyState
              icon={<CarFront className="h-7 w-7" />}
              title={
                isApiError(carsQuery.error) && carsQuery.error.status === 429
                  ? 'Слишком много запросов'
                  : 'Не удалось загрузить объявления'
              }
              description={
                isApiError(carsQuery.error) && carsQuery.error.status === 429
                  ? 'Сработал лимит запросов API Gateway. Подождите несколько секунд и нажмите «Повторить».'
                  : 'Проверьте подключение к API Gateway и повторите попытку.'
              }
              action={
                <Button variant="primary" onClick={() => void carsQuery.refetch()}>
                  Повторить
                </Button>
              }
            />
          ) : carsQuery.isPending ? (
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-3">
              {Array.from({ length: 6 }).map((_, idx) => (
                <CarCardSkeleton key={idx} />
              ))}
            </div>
          ) : cars.length === 0 ? (
            <EmptyState
              icon={<CarFront className="h-7 w-7" />}
              title="Ничего не найдено"
              description={
                activeFiltersCount > 0
                  ? 'По выбранным фильтрам нет подходящих автомобилей. Попробуйте смягчить условия поиска.'
                  : 'В каталоге пока нет активных объявлений — станьте первым!'
              }
              action={
                activeFiltersCount > 0 ? (
                  <Button variant="gold-outline" onClick={handleResetFilters}>
                    Сбросить фильтры
                  </Button>
                ) : (
                  <Link to="/cars/new">
                    <Button variant="primary">Подать объявление</Button>
                  </Link>
                )
              }
            />
          ) : (
            <>
              <AnimatePresence mode="wait" initial={false}>
                <motion.div
                  key={carsListKey}
                  initial={{ opacity: 0, y: 6 }}
                  animate={{ opacity: 1, y: 0 }}
                  exit={{ opacity: 0, y: -4 }}
                  transition={{ duration: 0.18, ease: [0.22, 1, 0.36, 1] }}
                  className={cn(
                    viewMode === 'list'
                      ? 'flex flex-col gap-3.5'
                      : 'grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-3',
                  )}
                >
                  {cars.map((car) => (
                    <CarCard
                      key={car.id}
                      car={car}
                      viewMode={viewMode}
                      isFavourite={favouriteIds.has(car.id)}
                      onToggleFavourite={(carId, isFav) =>
                        toggleFavourite.mutate({ carId, isCurrentlyFavourite: isFav })
                      }
                    />
                  ))}
                </motion.div>
              </AnimatePresence>

              {carsQuery.data && (
                <Pagination
                  page={carsQuery.data.page}
                  totalPages={carsQuery.data.totalPages}
                  onPageChange={handlePageChange}
                  className="pt-4"
                />
              )}
            </>
          )}
        </section>
      </div>

      <Drawer
        open={mobileFiltersOpen}
        onClose={() => setMobileFiltersOpen(false)}
        title="Фильтры поиска"
        side="left"
        footer={
          <Button className="w-full" onClick={() => setMobileFiltersOpen(false)}>
            Показать результаты · {formatNumber(totalFound)} авто
          </Button>
        }
      >
        <CarFiltersPanel
          criteria={criteria}
          onChange={(patch) => updateCriteria(patch)}
          onReset={() => {
            handleResetFilters();
            setMobileFiltersOpen(false);
          }}
          activeCount={activeFiltersCount}
        />
      </Drawer>
    </div>
  );
}
