import { useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { CarFront, PlusCircle, SlidersHorizontal, Sparkles } from 'lucide-react';
import { CAR_SORT_BY, CAR_SORT_OPTIONS, type CarSortByValue } from '@/shared/config/carConstants';
import { formatNumber } from '@/shared/lib/formatters';
import {
  Badge,
  Button,
  CarCardSkeleton,
  Card,
  Drawer,
  EmptyState,
  Pagination,
  Select,
} from '@/shared/ui';
import { BrandStrip } from '@/features/catalog/components/BrandStrip';
import { useFavouriteIds, useToggleFavourite } from '@/features/favourites/hooks/useFavourites';
import { CarCard } from '@/features/listings/components/CarCard';
import { CarFiltersPanel } from '@/features/listings/components/CarFiltersPanel';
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

  const criteria = useMemo(() => parseSearchCriteriaFromUrl(searchParams), [searchParams]);
  const activeFiltersCount = useMemo(() => countActiveFilters(criteria), [criteria]);

  const countQuery = useActiveCarsCount();
  const carsQuery = useSearchCars(criteria);
  const favouriteIds = useFavouriteIds();
  const toggleFavourite = useToggleFavourite();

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
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  const totalFound = carsQuery.data?.totalCount ?? 0;
  const cars = carsQuery.data?.items ?? [];

  return (
    <div className="space-y-8">
      <section className="relative overflow-hidden rounded-3xl border border-gold-400/20 bg-gradient-to-br from-obsidian-900 via-obsidian-950 to-obsidian-900 p-6 sm:p-8 lg:p-10">
        <div className="pointer-events-none absolute -top-24 -right-24 h-72 w-72 rounded-full bg-ember-500/15 blur-3xl" />
        <div className="pointer-events-none absolute -bottom-24 left-1/3 h-64 w-64 rounded-full bg-gold-400/10 blur-3xl" />

        <div className="relative flex flex-col gap-6 lg:flex-row lg:items-center lg:justify-between">
          <div className="max-w-2xl space-y-3">
            <Badge variant="gold" className="w-fit">
              <Sparkles className="h-3.5 w-3.5" />
              {countQuery.data !== undefined
                ? `${formatNumber(countQuery.data)} активных объявлений`
                : 'Проверенный автокаталог'}
            </Badge>
            <h1 className="text-3xl font-extrabold tracking-tight text-white sm:text-4xl lg:text-[42px] lg:leading-[1.12]">
              Найдите автомобиль <span className="text-gold-gradient">мечты</span> без лишнего шума
            </h1>
            <p className="text-sm leading-relaxed text-zinc-400 sm:text-base">
              Гибкий подбор по характеристикам, комплектации и локации с мгновенным пересчётом цен в USD, BYN и RUB.
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-3">
            <Link to="/cars/new">
              <Button size="lg" leftIcon={<PlusCircle className="h-4.5 w-4.5" />}>
                Продать автомобиль
              </Button>
            </Link>
            <Button
              variant="secondary"
              size="lg"
              className="lg:hidden"
              leftIcon={<SlidersHorizontal className="h-4 w-4 text-ember-400" />}
              onClick={() => setMobileFiltersOpen(true)}
            >
              Фильтры {activeFiltersCount > 0 ? `(${activeFiltersCount})` : ''}
            </Button>
          </div>
        </div>
      </section>

      <BrandStrip
        selectedBrandId={criteria.brandId}
        onSelectBrand={(brandId) =>
          updateCriteria({ brandId, modelId: undefined, generationId: undefined })
        }
      />

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        <aside className="hidden lg:col-span-3 lg:block">
          <Card className="sticky top-22 max-h-[calc(100vh-6.5rem)] overflow-y-auto p-5">
            <CarFiltersPanel
              criteria={criteria}
              onChange={(patch) => updateCriteria(patch)}
              onReset={handleResetFilters}
              activeCount={activeFiltersCount}
            />
          </Card>
        </aside>

        <section className="space-y-5 lg:col-span-9">
          <div className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-white/8 bg-obsidian-900/75 px-4 py-3">
            <div className="flex items-center gap-3">
              <p className="text-sm font-semibold text-zinc-300">
                Найдено:{' '}
                <span className="font-mono font-bold text-gold-300">
                  {carsQuery.isPending ? '…' : formatNumber(totalFound)}
                </span>
              </p>
              <Button
                variant="secondary"
                size="sm"
                className="lg:hidden"
                leftIcon={<SlidersHorizontal className="h-3.5 w-3.5 text-ember-400" />}
                onClick={() => setMobileFiltersOpen(true)}
              >
                Фильтры {activeFiltersCount > 0 ? `(${activeFiltersCount})` : ''}
              </Button>
            </div>

            <div className="w-full sm:w-52">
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
              />
            </div>
          </div>

          {carsQuery.isError ? (
            <EmptyState
              icon={<CarFront className="h-7 w-7" />}
              title="Не удалось загрузить объявления"
              description="Проверьте подключение к API Gateway и повторите попытку."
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
                  <Button variant="gold" onClick={handleResetFilters}>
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
              <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-3">
                {cars.map((car) => (
                  <CarCard
                    key={car.id}
                    car={car}
                    isFavourite={favouriteIds.has(car.id)}
                    onToggleFavourite={(carId, isFav) =>
                      toggleFavourite.mutate({ carId, isCurrentlyFavourite: isFav })
                    }
                  />
                ))}
              </div>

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
            Показать результаты ({formatNumber(totalFound)})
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
