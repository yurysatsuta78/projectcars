import { useState } from 'react';
import { Link } from 'react-router-dom';
import { AnimatePresence, motion } from 'motion/react';
import { CalendarClock, CheckCircle2, Flame, Gavel, PlusCircle, Search, ShieldCheck } from 'lucide-react';
import { useTheme } from '@/shared/config/themeContext';
import { formatNumber } from '@/shared/lib/formatters';
import {
  Button,
  Card,
  CarCardSkeleton,
  Checkbox,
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

  const { connected } = useAuctionHub({ joinFeed: true });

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

  function handleTabChange(nextTab: AuctionFeedTab) {
    setTab(nextTab);
    setPage(1);
  }

  return (
    <div className="space-y-4 sm:space-y-5">
      {/* Hero matching CatalogHero studio backdrop */}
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

        <div className="relative z-10 flex flex-col justify-between gap-4 px-4 py-4 sm:px-7 sm:py-5 md:flex-row md:items-center lg:py-6">
          <div className="space-y-1.5 lg:max-w-[58%]">
            <div className="inline-flex w-fit items-center gap-2 rounded-full border border-white/10 bg-obsidian-950/70 px-2.5 py-0.5 text-[11px] font-medium text-zinc-300">
              <span
                className={
                  connected
                    ? 'h-1.5 w-1.5 rounded-full bg-emerald-400'
                    : 'h-1.5 w-1.5 rounded-full bg-gold-400'
                }
              />
              <span>{connected ? 'Торги в реальном времени · Live' : 'Онлайн-аукцион'}</span>
            </div>

            <h1 className="text-xl leading-snug font-extrabold tracking-tight text-white sm:text-2xl lg:text-[30px] lg:leading-[1.15]">
              Автоаукцион <span className="text-gold-gradient">в реальном времени</span>
            </h1>
            <p className="max-w-lg text-xs leading-relaxed text-zinc-400 sm:text-[13px]">
              Прозрачные торги с антиснайпингом (+2 мин.), проверкой VIN и возвратным холдом $50 на карте.
            </p>
          </div>

          <Link to="/auctions/new" className="w-fit shrink-0">
            <Button size="sm" leftIcon={<PlusCircle className="h-4 w-4" />}>
              Выставить авто на аукцион
            </Button>
          </Link>
        </div>
      </section>

      {/* Tabs + filters toolbar matching CatalogPage */}
      <Card className="space-y-3.5 p-4">
        <div className="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
          <Tabs
            layoutId="auction-feed-tabs"
            value={tab}
            onChange={handleTabChange}
            options={[
              { value: 'active', label: 'Активные', icon: <Flame className="h-4 w-4" /> },
              { value: 'scheduled', label: 'Скоро начнутся', icon: <CalendarClock className="h-4 w-4" /> },
              { value: 'completed', label: 'Завершённые', icon: <CheckCircle2 className="h-4 w-4" /> },
            ]}
          />

          <div className="flex flex-wrap items-center gap-2.5">
            <div className="w-full sm:w-60">
              <Input
                placeholder="Поиск по марке, модели, VIN..."
                value={search}
                onChange={(e) => {
                  setSearch(e.target.value);
                  setPage(1);
                }}
                leftIcon={<Search className="h-4 w-4" />}
                className="h-9 rounded-lg text-xs"
              />
            </div>
            <div className="w-full sm:w-48">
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

        <div className="flex flex-wrap items-center justify-between gap-3 border-t border-white/8 pt-3">
          <div className="flex flex-wrap items-center gap-5">
            <Checkbox
              label="Только без резервной цены"
              checked={noReserveOnly}
              onChange={(e) => {
                setNoReserveOnly(e.target.checked);
                setPage(1);
              }}
            />
            <Checkbox
              label="Только с подтверждённым VIN"
              checked={vinVerifiedOnly}
              onChange={(e) => {
                setVinVerifiedOnly(e.target.checked);
                setPage(1);
              }}
            />
          </div>

          <div className="flex items-center gap-4 text-xs text-zinc-400">
            <span className="hidden items-center gap-1.5 sm:inline-flex">
              <ShieldCheck className="h-3.5 w-3.5 text-emerald-400" />
              Холд $50 возвращается автоматически
            </span>
            <span className="font-semibold text-zinc-300">
              Найдено:{' '}
              <span className="font-mono font-bold text-gold-400">
                {lotsQuery.isPending ? '…' : formatNumber(totalFound)}
              </span>
            </span>
          </div>
        </div>
      </Card>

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
          description="Попробуйте изменить фильтры или выставите свой автомобиль на торги."
          action={
            <Link to="/auctions/new">
              <Button variant="primary">Выставить авто на аукцион</Button>
            </Link>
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
                <AuctionCard key={lot.id} lot={lot} />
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
    </div>
  );
}
