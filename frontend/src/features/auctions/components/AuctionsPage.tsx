import { useState } from 'react';
import { Link } from 'react-router-dom';
import { CalendarClock, CheckCircle2, Flame, Gavel, PlusCircle, Search, ShieldCheck, Wifi } from 'lucide-react';
import {
  Badge,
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

  function handleTabChange(nextTab: AuctionFeedTab) {
    setTab(nextTab);
    setPage(1);
  }

  return (
    <div className="space-y-6">
      <Card className="relative overflow-hidden border-gold-400/25 bg-gradient-to-br from-obsidian-900 via-obsidian-900 to-ember-500/10 p-6 sm:p-8">
        <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
          <div className="space-y-2">
            <div className="flex flex-wrap items-center gap-2">
              <Badge variant="gold">
                <Gavel className="h-3.5 w-3.5" />
                Онлайн-аукцион
              </Badge>
              {connected && (
                <Badge variant="success">
                  <Wifi className="h-3 w-3" />
                  Live
                </Badge>
              )}
            </div>
            <h1 className="text-2xl font-extrabold tracking-tight text-white sm:text-3xl">
              Автоаукцион в реальном времени
            </h1>
            <p className="max-w-2xl text-sm text-zinc-300">
              Прозрачные торги с антиснайпингом (+2 мин.), премодерацией, проверкой VIN и гарантийным задатком $50.
            </p>
          </div>

          <Link to="/auctions/new" className="shrink-0">
            <Button size="md" leftIcon={<PlusCircle className="h-4 w-4" />}>
              Выставить авто на аукцион
            </Button>
          </Link>
        </div>
      </Card>

      <div className="flex flex-col gap-4 lg:flex-row lg:items-center lg:justify-between">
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

        <div className="flex flex-wrap items-center gap-3">
          <div className="w-full sm:w-60">
            <Input
              placeholder="Поиск по марке, модели, VIN..."
              value={search}
              onChange={(e) => {
                setSearch(e.target.value);
                setPage(1);
              }}
              leftIcon={<Search className="h-4 w-4" />}
            />
          </div>
          <div className="w-full sm:w-48">
            <Select
              value={sortBy ?? 'ending_soon'}
              onChange={(e) => setSortBy(e.target.value as AuctionLotsFilter['sortBy'])}
              options={SORT_OPTIONS}
            />
          </div>
        </div>
      </div>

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
        <span className="inline-flex items-center gap-1.5 text-xs text-zinc-400">
          <ShieldCheck className="h-4 w-4 text-emerald-400" />
          Задаток $50 возвращается проигравшим автоматически
        </span>
      </div>

      {lotsQuery.isLoading ? (
        <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3">
          {Array.from({ length: 6 }).map((_, idx) => (
            <CarCardSkeleton key={idx} />
          ))}
        </div>
      ) : !lotsQuery.data?.items.length ? (
        <EmptyState
          icon={<Gavel className="h-8 w-8" />}
          title="Лотов пока нет"
          description="Попробуйте изменить фильтры или выставите свой автомобиль на торги."
        />
      ) : (
        <>
          <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {lotsQuery.data.items.map((lot) => (
              <AuctionCard key={lot.id} lot={lot} />
            ))}
          </div>

          {lotsQuery.data.totalPages > 1 && (
            <Pagination
              page={page}
              totalPages={lotsQuery.data.totalPages}
              onPageChange={setPage}
            />
          )}
        </>
      )}
    </div>
  );
}
