import { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { AnimatePresence, motion } from 'motion/react';
import {
  ArrowLeft,
  CheckCircle2,
  Clock,
  Flame,
  Gavel,
  MapPin,
  ShieldCheck,
  Wifi,
} from 'lucide-react';
import { ApiError } from '@/shared/api/errors';
import { cn } from '@/shared/lib/cn';
import {
  formatEnginePower,
  formatEngineVolume,
  formatMileage,
  formatNumber,
  formatRelativeDate,
} from '@/shared/lib/formatters';
import { Badge, Button, Card, Input, Skeleton, useToast } from '@/shared/ui';
import { useAuth } from '@/features/auth/hooks/AuthContext';
import { useAuctionLotDetail, usePlaceBid } from '@/features/auctions/hooks/useAuctionQueries';
import { useCreateCheckoutSession } from '@/features/billing/hooks/useBillingQueries';
import { useAuctionHub } from '@/features/auctions/hooks/useAuctionHub';
import { useCountdown } from '@/features/auctions/hooks/useCountdown';
import { AUCTION_STATUS_META } from '@/features/auctions/types/auctionTypes';
import { PostAuctionPanel } from '@/features/auctions/components/PostAuctionPanel';
import { AuctionQuestionsPanel } from '@/features/auctions/components/AuctionQuestionsPanel';

export function AuctionDetailPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { isAuthenticated } = useAuth();
  const toast = useToast();

  const lotQuery = useAuctionLotDetail(id);
  const placeBidMutation = usePlaceBid(id ?? '');
  const createSessionMutation = useCreateCheckoutSession();
  const { connected } = useAuctionHub({ lotId: id });

  const [selectedImageIdx, setSelectedImageIdx] = useState(0);
  const [customBid, setCustomBid] = useState('');

  const lot = lotQuery.data;
  const countdown = useCountdown(
    lot?.status === 'Scheduled' ? lot.startsAtUtc : (lot?.endsAtUtc ?? ''),
  );

  if (lotQuery.isLoading) {
    return (
      <div className="space-y-6">
        <Skeleton className="h-8 w-64" />
        <div className="grid grid-cols-1 gap-6 lg:grid-cols-3">
          <Skeleton className="h-96 lg:col-span-2" />
          <Skeleton className="h-96" />
        </div>
      </div>
    );
  }

  if (!lot) {
    return (
      <Card className="p-8 text-center">
        <p className="text-lg font-bold text-white">Лот не найден</p>
        <Link to="/auctions" className="mt-4 inline-block">
          <Button variant="secondary">Вернуться к аукционам</Button>
        </Link>
      </Card>
    );
  }

  const statusMeta = AUCTION_STATUS_META[lot.status];
  const activeImage = lot.images[selectedImageIdx] ?? lot.images[0];
  const canBid = lot.status === 'Active' && !countdown.isEnded && !lot.isCurrentUserSeller;

  async function submitBid(amount: number) {
    if (!isAuthenticated) {
      toast.info('Войдите в аккаунт, чтобы делать ставки');
      return;
    }
    if (!Number.isFinite(amount) || amount < lot!.minimumNextBid) {
      toast.error(`Минимальная следующая ставка: $${formatNumber(lot!.minimumNextBid)}`);
      return;
    }

    try {
      const res = await placeBidMutation.mutateAsync(amount);
      setCustomBid('');
      if (res.status === 'PendingDeposit') {
        const session = await createSessionMutation.mutateAsync({
          lotId: lot!.id,
          bidId: res.bidId,
          role: 1,
        });
        if (!session.alreadyAuthorized && session.checkoutUrl) {
          toast.info('Переходим в платёжный шлюз для холда задатка $50');
          navigate(`${session.checkoutUrl}?returnTo=${encodeURIComponent(`/auctions/${lot!.id}`)}`);
        } else {
          toast.info('Применяем вашу ставку...');
        }
      } else {
        toast.success(
          res.antiSnipingTriggered
            ? 'Ставка принята! Антиснайпинг продлил торги на +2 мин.'
            : 'Ваша ставка принята!',
        );
      }
    } catch (err) {
      toast.error('Не удалось сделать ставку', err instanceof ApiError ? err.message : undefined);
    }
  }

  const specs = [
    { label: 'Год выпуска', value: String(lot.prodYear) },
    { label: 'Пробег', value: formatMileage(lot.mileage) },
    { label: 'Двигатель', value: `${formatEngineVolume(lot.engineVolume, lot.engineType)}, ${lot.engineType}` },
    { label: 'Мощность', value: formatEnginePower(lot.enginePower) },
    { label: 'Коробка передач', value: lot.transmissionType },
    { label: 'Привод', value: lot.driveTrain },
    { label: 'Кузов', value: lot.bodyType },
    { label: 'Цвет', value: lot.color },
    { label: 'Салон', value: `${lot.interiorMaterial}, ${lot.interiorColor}` },
    { label: 'Состояние', value: lot.carState },
    { label: 'Учёт', value: lot.registrationCountry },
  ];

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <Link
          to="/auctions"
          className="inline-flex items-center gap-1.5 text-sm font-semibold text-zinc-400 hover:text-white"
        >
          <ArrowLeft className="h-4 w-4" />
          К списку аукционов
        </Link>

        <div className="flex flex-wrap items-center gap-2">
          <Badge variant={statusMeta.variant}>{statusMeta.label}</Badge>
          {!lot.hasReserve ? (
            <Badge variant="gold">Без резерва</Badge>
          ) : lot.isReserveMet ? (
            <Badge variant="success">Резерв достигнут</Badge>
          ) : (
            <Badge variant="muted">Резерв не достигнут</Badge>
          )}
          {lot.isVinVerified ? (
            <Badge variant="success">
              <ShieldCheck className="h-3.5 w-3.5" />
              VIN подтверждён
            </Badge>
          ) : lot.vin ? (
            <Badge variant="default">
              <CheckCircle2 className="h-3.5 w-3.5" />
              VIN указан
            </Badge>
          ) : null}
          {connected && (
            <Badge variant="success">
              <Wifi className="h-3 w-3" />
              Live
            </Badge>
          )}
        </div>
      </div>

      <div>
        <h1 className="text-2xl font-extrabold text-white sm:text-3xl">{lot.title}</h1>
        <div className="mt-1 flex flex-wrap items-center gap-3 text-sm text-zinc-400">
          <span>{lot.prodYear} г.</span>
          <span>·</span>
          <span>{formatMileage(lot.mileage)}</span>
          {lot.cityName && (
            <>
              <span>·</span>
              <span className="inline-flex items-center gap-1">
                <MapPin className="h-3.5 w-3.5" />
                {lot.cityName}, {lot.regionName}
              </span>
            </>
          )}
          {lot.vin && (
            <>
              <span>·</span>
              <span className="font-mono text-xs text-zinc-300">VIN: {lot.vin}</span>
            </>
          )}
        </div>
      </div>

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-3">
        <div className="space-y-6 lg:col-span-2">
          <Card className="overflow-hidden p-0">
            <div className="aspect-[16/10] bg-obsidian-950">
              {activeImage ? (
                <img
                  src={activeImage.url}
                  alt={lot.title}
                  className="h-full w-full object-cover"
                />
              ) : (
                <div className="flex h-full items-center justify-center text-zinc-600">
                  <Gavel className="h-12 w-12" />
                </div>
              )}
            </div>
            {lot.images.length > 1 && (
              <div className="flex gap-2 overflow-x-auto p-3">
                {lot.images.map((img, idx) => (
                  <button
                    key={img.id}
                    type="button"
                    onClick={() => setSelectedImageIdx(idx)}
                    className={cn(
                      'h-16 w-24 shrink-0 cursor-pointer overflow-hidden rounded-lg border-2 transition-all',
                      idx === selectedImageIdx ? 'border-gold-400' : 'border-transparent opacity-70 hover:opacity-100',
                    )}
                  >
                    <img src={img.url} alt="" className="h-full w-full object-cover" />
                  </button>
                ))}
              </div>
            )}
          </Card>

          <PostAuctionPanel lot={lot} />

          <Card className="space-y-4 p-6">
            <h2 className="text-lg font-bold text-white">Характеристики</h2>
            <dl className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              {specs.map((item) => (
                <div key={item.label} className="flex justify-between gap-4 border-b border-white/6 pb-2 text-sm">
                  <dt className="text-zinc-400">{item.label}</dt>
                  <dd className="font-semibold text-white">{item.value}</dd>
                </div>
              ))}
            </dl>
          </Card>

          <Card className="space-y-3 p-6">
            <h2 className="text-lg font-bold text-white">Описание от продавца ({lot.sellerShortName})</h2>
            <p className="whitespace-pre-line text-sm leading-relaxed text-zinc-300">{lot.description}</p>
          </Card>

          <AuctionQuestionsPanel lot={lot} />
        </div>

        <div className="space-y-6">
          <Card className="sticky top-20 space-y-5 border-gold-400/25 p-5">
            {(lot.status === 'Active' || lot.status === 'Scheduled') && (
              <div
                className={cn(
                  'flex items-center justify-between rounded-xl border px-4 py-3',
                  lot.status === 'Active' && countdown.isAntiSnipingWindow
                    ? 'border-red-500/50 bg-red-500/15 text-red-200'
                    : 'border-white/10 bg-obsidian-950/70 text-gold-300',
                )}
              >
                <span className="inline-flex items-center gap-1.5 text-xs font-semibold">
                  {countdown.isAntiSnipingWindow ? <Flame className="h-4 w-4 text-red-400" /> : <Clock className="h-4 w-4" />}
                  {lot.status === 'Scheduled' ? 'До старта' : countdown.isAntiSnipingWindow ? 'Антиснайпинг (+2 мин.)' : 'До завершения'}
                </span>
                <span className="font-mono text-lg font-extrabold">{countdown.formatted}</span>
              </div>
            )}

            <div className="space-y-1">
              <span className="text-xs text-zinc-400">
                {lot.bidCount > 0 ? 'Текущая ставка' : 'Стартовая цена'}
              </span>
              <AnimatePresence mode="popLayout">
                <motion.div
                  key={lot.currentPrice}
                  initial={{ scale: 0.94, opacity: 0.6 }}
                  animate={{ scale: 1, opacity: 1 }}
                  transition={{ duration: 0.2 }}
                  className="text-3xl font-extrabold text-gold-300"
                >
                  ${formatNumber(lot.currentPrice)}
                </motion.div>
              </AnimatePresence>
              <div className="flex items-center justify-between text-xs text-zinc-400">
                <span>Ставок: {lot.bidCount}</span>
                <span>Шаг: +${formatNumber(lot.bidStep)}</span>
              </div>
              {lot.currentWinnerShortName && (
                <p className="text-xs text-emerald-300">
                  Лидер: <strong>{lot.currentWinnerShortName}</strong>
                </p>
              )}
            </div>

            {canBid && (
              <div className="space-y-3 border-t border-white/10 pt-4">
                <div className="grid grid-cols-3 gap-2">
                  {[0, 1, 2].map((extraSteps) => {
                    const amount = lot.minimumNextBid + extraSteps * lot.bidStep;
                    return (
                      <Button
                        key={extraSteps}
                        size="sm"
                        variant={extraSteps === 0 ? 'primary' : 'gold-outline'}
                        disabled={placeBidMutation.isPending}
                        onClick={() => void submitBid(amount)}
                      >
                        ${formatNumber(amount)}
                      </Button>
                    );
                  })}
                </div>

                <form
                  noValidate
                  className="flex gap-2"
                  onSubmit={(e) => {
                    e.preventDefault();
                    void submitBid(Number(customBid));
                  }}
                >
                  <Input
                    type="number"
                    min={lot.minimumNextBid}
                    step={lot.bidStep}
                    placeholder={`От $${formatNumber(lot.minimumNextBid)}`}
                    value={customBid}
                    onChange={(e) => setCustomBid(e.target.value)}
                  />
                  <Button type="submit" isLoading={placeBidMutation.isPending}>
                    Ставка
                  </Button>
                </form>

                {lot.hasActiveDeposit ? (
                  <p className="text-xs text-emerald-400">
                    Задаток $50 активен — ваши ставки применяются мгновенно.
                  </p>
                ) : (
                  <p className="text-xs text-zinc-400">
                    При первой ставке на лот откроется окно платёжного шлюза для временного холда <strong>$50</strong> на карте. При проигрыше сумма вернётся обратно на карту.
                  </p>
                )}
              </div>
            )}

            <div className="space-y-2 border-t border-white/10 pt-4">
              <h3 className="text-xs font-bold uppercase tracking-wider text-zinc-400">
                История ставок
              </h3>
              {lot.bids.length === 0 ? (
                <p className="text-xs text-zinc-500">Ставок пока нет — будьте первым!</p>
              ) : (
                <div className="max-h-72 space-y-2 overflow-y-auto pr-1">
                  <AnimatePresence initial={false}>
                    {lot.bids.map((bid) => (
                      <motion.div
                        key={bid.id}
                        initial={{ opacity: 0, y: -8 }}
                        animate={{ opacity: 1, y: 0 }}
                        exit={{ opacity: 0 }}
                        transition={{ duration: 0.18 }}
                        className="flex items-center justify-between rounded-lg border border-white/6 bg-obsidian-950/60 px-3 py-2 text-xs"
                      >
                        <div>
                          <span className="font-semibold text-white">{bid.bidderShortName}</span>
                          <span className="ml-2 text-zinc-500">{formatRelativeDate(bid.createdAtUtc)}</span>
                          {bid.status !== 'Accepted' && (
                            <span className="ml-2 text-ember-300">({bid.status})</span>
                          )}
                        </div>
                        <span className="font-mono font-bold text-gold-300">
                          ${formatNumber(bid.amount)}
                        </span>
                      </motion.div>
                    ))}
                  </AnimatePresence>
                </div>
              )}
            </div>
          </Card>
        </div>
      </div>
    </div>
  );
}
