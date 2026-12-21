import { useState } from 'react';
import { Link } from 'react-router-dom';
import { AnimatePresence, motion } from 'motion/react';
import {
  CalendarClock,
  CheckCircle2,
  Flame,
  Gavel,
  PlusCircle,
  RotateCcw,
  Search,
  SlidersHorizontal,
} from 'lucide-react';
import { useTheme } from '@/shared/config/themeContext';
import { formatNumber } from '@/shared/lib/formatters';
import {
  Button,
  Card,
  CarCardSkeleton,
  Checkbox,
  Drawer,
  EmptyState,
  Input,
  Pagination,
  Select,
  Tabs,
} from '@/shared/ui';
import { useAuctionLots } from '@/features/auctions/hooks/useAuctionQueries';
import { useAuctionHub } from '@/features/auctions/hooks/useAuctionHub';
import { AuctionCard } from '@/features/auctions/components/AuctionCard';
import type { AuctionFeedTab, AuctionLotsFilter } from '@/features/auctions/types/auctionTypes';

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
  const [search, setSearch] = useState('');
  const [sortBy, setSortBy] = useState<AuctionLotsFilter['sortBy']>('ending_soon');
  const [noReserveOnly, setNoReserveOnly] = useState(false);
  const [vinVerifiedOnly, setVinVerifiedOnly] = useState(false);
  const [page, setPage] = useState(1);
  const [mobileFiltersOpen, setMobileFiltersOpen] = useState(false);

  useAuctionHub({ joinFeed: true });

  const lotsQuery = useAuctionLots({
    tab,
    search,
    sortBy,
    noReserveOnly: noReserveOnly || undefined,
    vinVerifiedOnly: vinVerifiedOnly || undefined,
    page,
    pageSize: 12,
  });

  const totalFound = lotsQuery.data?.totalCount ?? 0;
  const lots = lotsQuery.data?.items ?? [];
  const lotsListKey = lots.map((l) => l.id).join(',');

  const activeFiltersCount =
    (search.trim() ? 1 : 0) + (noReserveOnly ? 1 : 0) + (vinVerifiedOnly ? 1 : 0);

  function handleTabChange(nextTab: AuctionFeedTab) {
    setTab(nextTab);
    setPage(1);
  }

  function handleResetFilters() {
    setSearch('');
    setNoReserveOnly(false);
    setVinVerifiedOnly(false);
    setPage(1);
  }

  const filtersContent = (
    <div className="space-y-5">
      <div className="flex items-center justify-between">
        <span className="text-sm font-bold text-white">Фильтры</span>
        {activeFiltersCount > 0 && (
          <button
            type="button"
            onClick={handleResetFilters}
            className="inline-flex cursor-pointer items-center gap-1 text-xs font-semibold text-gold-400 hover:text-gold-300"
          >
            <RotateCcw className="h-3 w-3" />
            Сбросить
          </button>
        )}
      </div>

      <Input
        label="Поиск"
        placeholder="Марка, модель, VIN..."
        value={search}
        onChange={(e) => {
          setSearch(e.target.value);
          setPage(1);
        }}
        leftIcon={<Search className="h-4 w-4" />}
      />

      <div className="space-y-3 border-t border-white/8 pt-4">
        <span className="block text-xs font-semibold tracking-wide text-zinc-400">Условия торгов</span>
        <Checkbox
          label="Без резервной цены"
          checked={noReserveOnly}
          onChange={(e) => {
            setNoReserveOnly(e.target.checked);
            setPage(1);
          }}
        />
        <Checkbox
          label="VIN подтверждён"
          checked={vinVerifiedOnly}
          onChange={(e) => {
            setVinVerifiedOnly(e.target.checked);
            setPage(1);
          }}
        />
      </div>

      <div className="border-t border-white/8 pt-4">
        <Link to="/auctions/new" className="block">
          <Button variant="primary" size="sm" className="w-full" leftIcon={<PlusCircle className="h-4 w-4" />}>
            Выставить авто на аукцион
          </Button>
        </Link>
        <p className="mt-2 text-[11px] leading-relaxed text-zinc-500">
          Премодерация, антиснайпинг +2 мин. и возвратный холд $50 на карте.
        </p>
      </div>
    </div>
  );

  return (
    <div className="[overflow-anchor:none]">
      {/* Hero matching CatalogHero 1:1 — nothing overlaps the car photo */}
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

          <div className="relative z-10 flex min-h-[116px] flex-col justify-center gap-1.5 px-4 py-3.5 sm:min-h-[156px] sm:gap-2.5 sm:px-7 sm:py-5 lg:min-h-[184px] lg:max-w-[54%] lg:py-6">
            <div className="hidden w-fit items-center gap-2 rounded-full border border-white/10 bg-obsidian-950/70 px-2.5 py-0.5 text-[11px] font-medium text-zinc-300 sm:inline-flex">
              <span className="h-1.5 w-1.5 rounded-full bg-gold-400" />
              <span>{formatNumber(totalFound)} лотов в разделе</span>
            </div>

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

      {/* 12-column CatalogPage layout: sticky left filters + clean unboxed toolbar & grid */}
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        <aside className="hidden lg:col-span-3 lg:block">
          <Card className="sticky top-20 p-4">{filtersContent}</Card>
        </aside>

        <section className="space-y-4 lg:col-span-9">
          <div className="flex flex-col gap-3 sm:flex-row sm:flex-wrap sm:items-center sm:justify-between">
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

            <div className="flex items-center gap-2 sm:justify-end">
              <Button
                variant="secondary"
                size="sm"
                className="h-9 shrink-0 whitespace-nowrap lg:hidden"
                leftIcon={<SlidersHorizontal className="h-3.5 w-3.5 text-ember-400" />}
                onClick={() => setMobileFiltersOpen(true)}
              >
                Фильтры{activeFiltersCount > 0 ? ` (${activeFiltersCount})` : ''}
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
        {filtersContent}
      </Drawer>
    </div>
  );
}
