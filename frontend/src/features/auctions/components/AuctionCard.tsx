import { memo, useState } from 'react';
import { Link } from 'react-router-dom';
import { CarFront, Clock, Flame, Gavel, ShieldCheck } from 'lucide-react';
import { prefetchRoute } from '@/app/routePrefetch';
import { CURRENCY_LIST, useCurrency } from '@/shared/config/currency';
import { cn } from '@/shared/lib/cn';
import { formatMileage, formatRelativeDate } from '@/shared/lib/formatters';
import { Badge, Card } from '@/shared/ui';
import { useCountdown } from '@/features/auctions/hooks/useCountdown';
import {
  AUCTION_STATUS_META,
  type AuctionLotSummary,
} from '@/features/auctions/types/auctionTypes';

export interface AuctionCardProps {
  lot: AuctionLotSummary;
  showStatusBadge?: boolean;
}

export const AuctionCard = memo(function AuctionCard({
  lot,
  showStatusBadge = false,
}: AuctionCardProps) {
  const { currency, formatPrice } = useCurrency();
  const [imageError, setImageError] = useState(false);

  const isScheduled = lot.status === 'Scheduled';
  const targetIso = isScheduled ? lot.startsAtUtc : lot.endsAtUtc;
  const countdown = useCountdown(targetIso);
  const statusMeta = AUCTION_STATUS_META[lot.status];
  const secondaryCurrencies = CURRENCY_LIST.filter((c) => c.code !== currency);

  const displayTitle = [lot.brandName, lot.modelName].filter(Boolean).join(' ') || lot.title;

  return (
    <Link
      to={`/auctions/${lot.id}`}
      onMouseEnter={() => prefetchRoute('auctionDetail')}
      onFocus={() => prefetchRoute('auctionDetail')}
      className="group block h-full"
    >
      <Card interactive className="flex h-full flex-col overflow-hidden">
        <div className="relative isolate aspect-[16/10] w-full shrink-0 overflow-hidden bg-obsidian-950">
          {lot.mainImageUrl && !imageError ? (
            <img
              src={lot.mainImageUrl}
              alt={`${displayTitle} ${lot.prodYear}`}
              loading="lazy"
              decoding="async"
              onError={() => setImageError(true)}
              className="block h-full w-full transform-gpu object-cover will-change-transform [backface-visibility:hidden] transition-transform duration-300 ease-out group-hover:scale-105"
            />
          ) : (
            <div className="flex h-full min-h-[160px] w-full flex-col items-center justify-center gap-2 bg-gradient-to-br from-obsidian-900 to-obsidian-950 text-zinc-600">
              <CarFront className="h-10 w-10 text-zinc-700" />
              <span className="text-xs font-medium">Нет фото</span>
            </div>
          )}

          <div className="pointer-events-none absolute inset-x-0 bottom-0 h-16 bg-gradient-to-t from-obsidian-950/90 to-transparent" />

          <div
            className={cn(
              'absolute top-2.5 left-2.5 flex flex-wrap gap-1.5',
              lot.isVinVerified && 'max-w-[calc(100%-74px)]',
            )}
          >
            {(showStatusBadge || lot.status !== 'Active') && (
              <Badge variant={statusMeta.variant} className="bg-obsidian-950/85">
                {statusMeta.label}
              </Badge>
            )}
            {!lot.hasReserve ? (
              <Badge variant="gold" className="bg-obsidian-950/85">
                Без резерва
              </Badge>
            ) : lot.isReserveMet ? (
              <Badge variant="default" className="bg-obsidian-950/85">
                Резерв достигнут
              </Badge>
            ) : null}
          </div>

          {lot.isVinVerified && (
            <div className="absolute top-2.5 right-2.5">
              <Badge variant="default" className="bg-obsidian-950/85 py-1 leading-none">
                <ShieldCheck className="h-3 w-3 shrink-0 text-gold-400" />
                <span className="leading-none">VIN</span>
              </Badge>
            </div>
          )}

          {(lot.status === 'Active' || isScheduled) && (
            <div
              className={cn(
                'absolute right-2.5 bottom-2 flex items-center gap-1 rounded-md border px-2 py-0.5 font-mono text-[11px] font-bold tabular-nums',
                lot.status === 'Active' && countdown.isAntiSnipingWindow
                  ? 'border-red-400/50 bg-red-500/90 text-white'
                  : 'border-white/10 bg-obsidian-950/85 text-zinc-200',
              )}
            >
              {lot.status === 'Active' && countdown.isAntiSnipingWindow ? (
                <Flame className="h-3 w-3" />
              ) : (
                <Clock className="h-3 w-3 text-gold-400" />
              )}
              <span>
                {isScheduled ? 'Старт: ' : ''}
                {countdown.formatted}
              </span>
            </div>
          )}
        </div>

        <div className="flex flex-1 flex-col p-4">
          <h3 className="line-clamp-1 text-[15px] font-bold text-white transition-colors group-hover:text-gold-300">
            <span>{lot.prodYear}</span>{' '}
            <span>{displayTitle}</span>
            {lot.generationName && (
              <span className="font-semibold text-zinc-300"> ({lot.generationName})</span>
            )}
          </h3>

          <p className="mt-1 line-clamp-1 text-xs text-zinc-400">
            {formatMileage(lot.mileage)}
            {' · '}
            {lot.bidCount > 0 ? `Текущая ставка (${lot.bidCount})` : 'Стартовая цена'}
          </p>

          <div className="mt-2.5">
            <p className="text-lg font-extrabold tracking-tight text-gold-400 tabular-nums">
              {formatPrice(lot.currentPrice)}
            </p>
            <p className="mt-0.5 truncate text-[11px] text-zinc-400 tabular-nums">
              ≈{' '}
              {secondaryCurrencies
                .map((item) => formatPrice(lot.currentPrice, item.code))
                .join(' / ')}
            </p>
          </div>

          <div className="mt-auto flex items-center justify-between gap-2 pt-3 text-[11px] text-zinc-400">
            <span className="truncate">
              <span className="font-medium text-zinc-300">{lot.cityName || 'Город не указан'}</span>
              {' · '}
              <span>{formatRelativeDate(lot.createdAtUtc)}</span>
            </span>
            <span className="flex shrink-0 items-center gap-1 font-semibold text-zinc-300">
              <Gavel className="h-3 w-3 text-gold-400" />
              {lot.bidCount}
            </span>
          </div>
        </div>
      </Card>
    </Link>
  );
});
