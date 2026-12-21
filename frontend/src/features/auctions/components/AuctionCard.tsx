import { Link } from 'react-router-dom';
import { motion } from 'motion/react';
import { CheckCircle2, Clock, Flame, Gavel, MapPin, ShieldCheck } from 'lucide-react';
import { formatMileage, formatNumber } from '@/shared/lib/formatters';
import { cn } from '@/shared/lib/cn';
import { Badge } from '@/shared/ui';
import { useCountdown } from '@/features/auctions/hooks/useCountdown';
import {
  AUCTION_STATUS_META,
  type AuctionLotSummary,
} from '@/features/auctions/types/auctionTypes';

export interface AuctionCardProps {
  lot: AuctionLotSummary;
}

export function AuctionCard({ lot }: AuctionCardProps) {
  const isScheduled = lot.status === 'Scheduled';
  const targetIso = isScheduled ? lot.startsAtUtc : lot.endsAtUtc;
  const countdown = useCountdown(targetIso);
  const statusMeta = AUCTION_STATUS_META[lot.status];

  return (
    <motion.div
      layout
      whileHover={{ y: -3 }}
      transition={{ duration: 0.18 }}
      className="group overflow-hidden rounded-2xl border border-white/10 bg-obsidian-900/90 transition-colors hover:border-gold-400/40"
    >
      <Link to={`/auctions/${lot.id}`} className="block">
        <div className="relative aspect-[16/10] overflow-hidden bg-obsidian-950">
          {lot.mainImageUrl ? (
            <img
              src={lot.mainImageUrl}
              alt={lot.title}
              loading="lazy"
              className="h-full w-full object-cover transition-transform duration-300 group-hover:scale-105"
            />
          ) : (
            <div className="flex h-full items-center justify-center text-zinc-600">
              <Gavel className="h-10 w-10" />
            </div>
          )}

          <div className="absolute top-3 left-3 flex flex-wrap gap-1.5">
            <Badge variant={statusMeta.variant}>{statusMeta.label}</Badge>
            {!lot.hasReserve ? (
              <Badge variant="gold">Без резерва</Badge>
            ) : lot.isReserveMet ? (
              <Badge variant="success">Резерв достигнут</Badge>
            ) : null}
          </div>

          {lot.isVinVerified && (
            <div className="absolute top-3 right-3">
              <Badge variant="success">
                <ShieldCheck className="h-3 w-3" />
                VIN
              </Badge>
            </div>
          )}

          {(lot.status === 'Active' || isScheduled) && (
            <div
              className={cn(
                'absolute right-3 bottom-3 flex items-center gap-1.5 rounded-lg px-2.5 py-1 font-mono text-xs font-bold backdrop-blur-md',
                lot.status === 'Active' && countdown.isAntiSnipingWindow
                  ? 'bg-red-500/90 text-white'
                  : 'bg-black/75 text-gold-300',
              )}
            >
              {lot.status === 'Active' && countdown.isAntiSnipingWindow ? (
                <Flame className="h-3.5 w-3.5" />
              ) : (
                <Clock className="h-3.5 w-3.5" />
              )}
              <span>
                {isScheduled ? 'Старт через ' : ''}
                {countdown.formatted}
              </span>
            </div>
          )}
        </div>

        <div className="space-y-3 p-4">
          <div>
            <h3 className="truncate text-base font-extrabold text-white group-hover:text-gold-300">
              {lot.title}
            </h3>
            <div className="mt-1 flex flex-wrap items-center gap-2 text-xs text-zinc-400">
              <span>{lot.prodYear} г.</span>
              <span>·</span>
              <span>{formatMileage(lot.mileage)}</span>
              {lot.cityName && (
                <>
                  <span>·</span>
                  <span className="inline-flex items-center gap-1">
                    <MapPin className="h-3 w-3" />
                    {lot.cityName}
                  </span>
                </>
              )}
            </div>
          </div>

          <div className="flex items-end justify-between border-t border-white/8 pt-3">
            <div>
              <span className="block text-[11px] text-zinc-400">
                {lot.bidCount > 0 ? 'Текущая ставка' : 'Стартовая цена'}
              </span>
              <span className="text-xl font-extrabold text-gold-300">
                ${formatNumber(lot.currentPrice)}
              </span>
            </div>

            <div className="text-right">
              <span className="inline-flex items-center gap-1 text-xs font-semibold text-zinc-300">
                <Gavel className="h-3.5 w-3.5 text-ember-400" />
                {lot.bidCount} {lot.bidCount === 1 ? 'ставка' : 'ставок'}
              </span>
              {lot.hasVin && !lot.isVinVerified && (
                <span className="mt-0.5 flex items-center justify-end gap-1 text-[11px] text-zinc-500">
                  <CheckCircle2 className="h-3 w-3" />
                  VIN указан
                </span>
              )}
            </div>
          </div>
        </div>
      </Link>
    </motion.div>
  );
}
