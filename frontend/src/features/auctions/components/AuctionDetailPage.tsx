import { useMemo, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { AnimatePresence, motion } from 'motion/react';
import {
  ArrowLeft,
  Calendar,
  CarFront,
  Check,
  CheckCircle2,
  Clock,
  Flame,
  Gavel,
  MapPin,
  Share2,
  ShieldCheck,
  Wifi,
} from 'lucide-react';
import { ApiError } from '@/shared/api/errors';
import { CAR_OPTION_GROUPS } from '@/shared/config/carConstants';
import { CURRENCY_LIST, useCurrency } from '@/shared/config/currency';
import { cn } from '@/shared/lib/cn';
import {
  formatDate,
  formatEnginePower,
  formatEngineVolume,
  formatMileage,
  formatNumber,
  formatRelativeDate,
} from '@/shared/lib/formatters';
import { Badge, Button, Card, EmptyState, Input, Skeleton, useToast } from '@/shared/ui';
import { useAuth } from '@/features/auth/hooks/AuthContext';
import { CarGallery } from '@/features/listings/components/CarGallery';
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
  const { currency, formatPrice } = useCurrency();
  const toast = useToast();

  const lotQuery = useAuctionLotDetail(id);
  const placeBidMutation = usePlaceBid(id ?? '');
  const createSessionMutation = useCreateCheckoutSession();
  const { connected } = useAuctionHub({ lotId: id });

  const [customBid, setCustomBid] = useState('');

  const lot = lotQuery.data;
  const countdown = useCountdown(
    lot?.status === 'Scheduled' ? lot.startsAtUtc : (lot?.endsAtUtc ?? ''),
  );

  const galleryImages = useMemo(
    () =>
      (lot?.images ?? []).map((img) => ({
        id: img.id,
        imageUrl: img.url,
        sortOrder: img.sortOrder,
        isMain: img.isMain,
      })),
    [lot?.images],
  );

  const activeOptionGroups = useMemo(
    () =>
      CAR_OPTION_GROUPS.map((group) => ({
        title: group.title,
        items: group.items.filter((item) => lot?.options?.[item.key]),
      })).filter((group) => group.items.length > 0),
    [lot?.options],
  );

  if (lotQuery.isPending) {
    return (
      <div className="space-y-6">
        <Skeleton className="h-8 w-44" />
        <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
          <div className="space-y-4 lg:col-span-8">
            <Skeleton className="aspect-[16/10] w-full rounded-2xl" />
            <Skeleton className="h-48 w-full rounded-2xl" />
          </div>
          <div className="space-y-4 lg:col-span-4">
            <Skeleton className="h-80 w-full rounded-2xl" />
            <Skeleton className="h-48 w-full rounded-2xl" />
          </div>
        </div>
      </div>
    );
  }

  if (lotQuery.isError || !lot) {
    return (
      <div className="py-12">
        <EmptyState
          icon={<CarFront className="h-7 w-7" />}
          title="Аукционный лот не найден"
          description="Возможно, он был отменён или ещё не опубликован."
          action={
            <Link to="/auctions">
              <Button variant="primary">Вернуться к аукционам</Button>
            </Link>
          }
        />
      </div>
    );
  }

  const statusMeta = AUCTION_STATUS_META[lot.status];
  const canBid = lot.status === 'Active' && !countdown.isEnded && !lot.isCurrentUserSeller;
  const displayTitle = [lot.brandName, lot.modelName].filter(Boolean).join(' ') || lot.title;

  async function handleCopyLink() {
    try {
      await navigator.clipboard.writeText(window.location.href);
      toast.success('Ссылка скопирована');
    } catch {
      toast.error('Не удалось скопировать ссылку');
    }
  }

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
    { label: 'Цвет кузова', value: lot.color },
    { label: 'Салон', value: `${lot.interiorMaterial}, ${lot.interiorColor}` },
    { label: 'Состояние', value: lot.carState },
    { label: 'Учёт', value: lot.registrationCountry },
    ...(lot.vin ? [{ label: 'VIN', value: lot.vin }] : []),
  ];

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <Link
          to="/auctions"
          className="inline-flex items-center gap-2 text-sm font-semibold text-zinc-400 transition-colors hover:text-gold-300"
        >
          <ArrowLeft className="h-4 w-4" />
          Назад к аукционам
        </Link>

        <div className="flex flex-wrap items-center gap-3 text-xs text-zinc-500">
          <span className="flex items-center gap-1">
            <Calendar className="h-3.5 w-3.5" />
            {formatDate(lot.createdAtUtc)}
          </span>
          {lot.cityName && (
            <span className="flex items-center gap-1 text-zinc-400">
              <MapPin className="h-3.5 w-3.5 text-gold-400" />
              {lot.cityName}
              {lot.regionName ? `, ${lot.regionName}` : ''}
            </span>
          )}
          {connected && (
            <span className="inline-flex items-center gap-1.5 text-zinc-400">
              <Wifi className="h-3.5 w-3.5 text-gold-400" />
              Live
            </span>
          )}
        </div>
      </div>

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        <div className="space-y-6 lg:col-span-8">
          <CarGallery images={galleryImages} title={`${displayTitle}, ${lot.prodYear}`} />

          <PostAuctionPanel lot={lot} />

          <Card className="p-6">
            <h2 className="text-lg font-extrabold text-white">Характеристики</h2>
            <dl className="mt-4 grid grid-cols-1 gap-x-6 gap-y-3 sm:grid-cols-2">
              {specs.map((item) => (
                <div
                  key={item.label}
                  className="flex items-baseline justify-between gap-4 border-b border-white/6 pb-2.5 text-sm"
                >
                  <dt className="text-zinc-400">{item.label}</dt>
                  <dd className="text-right font-semibold text-white">{item.value}</dd>
                </div>
              ))}
            </dl>
          </Card>

          <Card className="p-6">
            <h2 className="text-lg font-extrabold text-white">
              Описание от продавца <span className="text-sm font-normal text-zinc-400">({lot.sellerShortName})</span>
            </h2>
            <p className="mt-3 whitespace-pre-line text-sm leading-relaxed text-zinc-300">
              {lot.description}
            </p>
          </Card>

          {activeOptionGroups.length > 0 && (
            <Card className="p-6">
              <h2 className="mb-4 text-lg font-bold text-white">Комплектация и опции</h2>
              <div className="grid grid-cols-1 gap-5 sm:grid-cols-2">
                {activeOptionGroups.map((group) => (
                  <div key={group.title} className="space-y-2.5">
                    <h3 className="text-xs font-bold tracking-wider text-gold-400 uppercase">
                      {group.title}
                    </h3>
                    <ul className="space-y-1.5">
                      {group.items.map((item) => (
                        <li key={item.key} className="flex items-center gap-2 text-sm text-zinc-200">
                          <Check className="h-4 w-4 shrink-0 text-ember-400" />
                          {item.label}
                        </li>
                      ))}
                    </ul>
                  </div>
                ))}
              </div>
            </Card>
          )}

          <AuctionQuestionsPanel lot={lot} />
        </div>

        <aside className="space-y-4 lg:col-span-4">
          <div className="sticky top-22 space-y-4">
            <Card className="border-gold-400/20 p-6">
              <div className="flex flex-wrap items-center gap-2">
                <Badge variant={statusMeta.variant}>{statusMeta.label}</Badge>
                {!lot.hasReserve ? (
                  <Badge variant="default">Без резерва</Badge>
                ) : lot.isReserveMet ? (
                  <Badge variant="default">Резерв достигнут</Badge>
                ) : (
                  <Badge variant="muted">Резерв не достигнут</Badge>
                )}
                {lot.isVinVerified ? (
                  <Badge variant="default">
                    <ShieldCheck className="h-3 w-3 text-gold-400" />
                    VIN подтверждён
                  </Badge>
                ) : lot.vin ? (
                  <Badge variant="default">
                    <CheckCircle2 className="h-3 w-3 text-zinc-400" />
                    VIN указан
                  </Badge>
                ) : null}
              </div>

              <div className="mt-3 flex items-start justify-between gap-2">
                <div>
                  <h1 className="text-2xl font-extrabold text-white">
                    {displayTitle}, {lot.prodYear}
                  </h1>
                  {lot.generationName && (
                    <p className="mt-0.5 text-sm text-zinc-400">{lot.generationName}</p>
                  )}
                </div>
                <Button
                  type="button"
                  variant="secondary"
                  size="icon"
                  onClick={handleCopyLink}
                  aria-label="Поделиться ссылкой"
                  title="Скопировать ссылку"
                  className="shrink-0"
                >
                  <Share2 className="h-4 w-4" />
                </Button>
              </div>

              {(lot.status === 'Active' || lot.status === 'Scheduled') && (
                <div
                  className={cn(
                    'mt-4 flex items-center justify-between rounded-xl border px-3.5 py-2.5',
                    lot.status === 'Active' && countdown.isAntiSnipingWindow
                      ? 'border-red-500/50 bg-red-500/15 text-red-200'
                      : 'border-white/10 bg-obsidian-950/80 text-gold-300',
                  )}
                >
                  <span className="inline-flex items-center gap-1.5 text-xs font-semibold">
                    {countdown.isAntiSnipingWindow ? (
                      <Flame className="h-4 w-4 text-red-400" />
                    ) : (
                      <Clock className="h-4 w-4 text-gold-400" />
                    )}
                    {lot.status === 'Scheduled'
                      ? 'До старта'
                      : countdown.isAntiSnipingWindow
                        ? 'Антиснайпинг (+2 мин.)'
                        : 'До завершения'}
                  </span>
                  <span className="font-mono text-base font-extrabold tabular-nums">
                    {countdown.formatted}
                  </span>
                </div>
              )}

              <div className="mt-4 rounded-xl border border-gold-400/20 bg-obsidian-950/80 p-4">
                <span className="text-[11px] font-medium uppercase tracking-wider text-zinc-400">
                  {lot.bidCount > 0 ? 'Текущая ставка' : 'Стартовая цена'}
                </span>
                <AnimatePresence mode="popLayout">
                  <motion.p
                    key={lot.currentPrice}
                    initial={{ scale: 0.96, opacity: 0.6 }}
                    animate={{ scale: 1, opacity: 1 }}
                    transition={{ duration: 0.18 }}
                    className="mt-1 font-mono text-3xl font-extrabold text-gold-400 tabular-nums"
                  >
                    {formatPrice(lot.currentPrice)}
                  </motion.p>
                </AnimatePresence>
                <div className="mt-1.5 flex flex-wrap gap-x-4 gap-y-1 font-mono text-xs text-zinc-400 tabular-nums">
                  {CURRENCY_LIST.filter((c) => c.code !== currency).map((c) => (
                    <span key={c.code}>≈ {formatPrice(lot.currentPrice, c.code)}</span>
                  ))}
                </div>
                <div className="mt-3 flex items-center justify-between border-t border-white/8 pt-2.5 text-xs text-zinc-400">
                  <span className="inline-flex items-center gap-1">
                    <Gavel className="h-3.5 w-3.5 text-gold-400" />
                    Ставок: <strong className="text-zinc-200">{lot.bidCount}</strong>
                  </span>
                  <span>Шаг: +${formatNumber(lot.bidStep)}</span>
                </div>
                {lot.currentWinnerShortName && (
                  <p className="mt-1.5 text-xs text-zinc-400">
                    Лидер: <strong className="text-gold-300">{lot.currentWinnerShortName}</strong>
                  </p>
                )}
              </div>

              {canBid && (
                <div className="mt-4 space-y-3">
                  <div className="grid grid-cols-3 gap-2">
                    {[0, 1, 2].map((extraSteps) => {
                      const amount = lot.minimumNextBid + extraSteps * lot.bidStep;
                      return (
                        <Button
                          key={extraSteps}
                          size="sm"
                          variant="secondary"
                          disabled={placeBidMutation.isPending || createSessionMutation.isPending}
                          onClick={() => void submitBid(amount)}
                          className="font-mono tabular-nums"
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
                    <Button
                      type="submit"
                      isLoading={placeBidMutation.isPending || createSessionMutation.isPending}
                    >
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

              {lot.isCurrentUserSeller && lot.status === 'PendingSellerDeposit' && (
                <div className="mt-4 space-y-2.5 rounded-xl border border-gold-400/25 bg-gold-400/5 p-3.5">
                  <p className="text-xs leading-relaxed text-zinc-300">
                    Чтобы заявка поступила на модерацию, завершите возвратный холд задатка{' '}
                    <strong className="text-gold-300">${formatNumber(lot.depositAmount)}</strong> на карте.
                  </p>
                  <Button
                    size="sm"
                    className="w-full"
                    isLoading={createSessionMutation.isPending}
                    onClick={async () => {
                      try {
                        const session = await createSessionMutation.mutateAsync({
                          lotId: lot.id,
                          role: 2,
                        });
                        if (!session.alreadyAuthorized && session.checkoutUrl) {
                          navigate(
                            `${session.checkoutUrl}?returnTo=${encodeURIComponent(`/auctions/${lot.id}`)}`,
                          );
                        } else {
                          toast.info('Задаток уже заморожен — обновляем статус лота...');
                        }
                      } catch (err) {
                        toast.error(
                          'Не удалось открыть оплату',
                          err instanceof ApiError ? err.message : undefined,
                        );
                      }
                    }}
                  >
                    Оплатить задаток ${formatNumber(lot.depositAmount)}
                  </Button>
                </div>
              )}
            </Card>

            <Card className="p-5">
              <h3 className="text-xs font-bold uppercase tracking-wider text-zinc-400">
                История ставок ({lot.bids.length})
              </h3>
              {lot.bids.length === 0 ? (
                <p className="mt-3 text-xs text-zinc-500">Ставок пока нет — будьте первым!</p>
              ) : (
                <div className="mt-3 max-h-72 space-y-2 overflow-y-auto pr-1">
                  <AnimatePresence initial={false}>
                    {lot.bids.map((bid) => (
                      <motion.div
                        key={bid.id}
                        initial={{ opacity: 0, y: -8 }}
                        animate={{ opacity: 1, y: 0 }}
                        exit={{ opacity: 0 }}
                        transition={{ duration: 0.18 }}
                        className="flex items-center justify-between rounded-xl border border-white/6 bg-obsidian-950/70 px-3 py-2 text-xs"
                      >
                        <div className="min-w-0">
                          <span className="font-semibold text-white">{bid.bidderShortName}</span>
                          <span className="ml-2 text-zinc-500">{formatRelativeDate(bid.createdAtUtc)}</span>
                          {bid.status !== 'Accepted' && (
                            <span className="ml-2 text-ember-300">({bid.status})</span>
                          )}
                        </div>
                        <span className="shrink-0 font-mono font-bold text-gold-400 tabular-nums">
                          ${formatNumber(bid.amount)}
                        </span>
                      </motion.div>
                    ))}
                  </AnimatePresence>
                </div>
              )}
            </Card>
          </div>
        </aside>
      </div>
    </div>
  );
}
