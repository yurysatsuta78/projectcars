import { Link, useNavigate, useParams } from 'react-router-dom';
import { ArrowLeft, Calendar, CarFront, Eye, Heart, Share2 } from 'lucide-react';
import { CAR_STATUS_META } from '@/shared/config/carConstants';
import { CURRENCY_LIST, useCurrency } from '@/shared/config/currency';
import { formatDate } from '@/shared/lib/formatters';
import { Badge, Button, Card, EmptyState, Skeleton, useToast } from '@/shared/ui';
import { useAuth } from '@/features/auth/hooks/AuthContext';
import { useFavouriteIds, useToggleFavourite } from '@/features/favourites/hooks/useFavourites';
import { CarGallery } from '@/features/listings/components/CarGallery';
import { CarManageActions } from '@/features/listings/components/detail/CarManageActions';
import { CarSpecsCard } from '@/features/listings/components/detail/CarSpecsCard';
import { SellerContactCard } from '@/features/listings/components/detail/SellerContactCard';
import { useCarById } from '@/features/listings/hooks/useCarsQueries';
import { getCarTitle } from '@/features/listings/types/carTypes';

function hasPreviousHistoryEntry(): boolean {
  const state = window.history.state as { idx?: unknown } | null;
  return typeof state?.idx === 'number' && state.idx > 0;
}

export function CarDetailPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const toast = useToast();
  const { user, isAdmin } = useAuth();
  const { currency, formatPrice } = useCurrency();

  const carQuery = useCarById(id);
  const favouriteIds = useFavouriteIds();
  const toggleFavourite = useToggleFavourite();

  function handleBack() {
    if (hasPreviousHistoryEntry()) {
      navigate(-1);
    } else {
      navigate('/');
    }
  }

  if (carQuery.isPending) {
    return (
      <div className="space-y-6">
        <Skeleton className="h-8 w-44" />
        <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
          <div className="space-y-4 lg:col-span-8">
            <Skeleton className="aspect-[16/10] w-full rounded-2xl" />
            <Skeleton className="h-48 w-full rounded-2xl" />
          </div>
          <div className="space-y-4 lg:col-span-4">
            <Skeleton className="h-64 w-full rounded-2xl" />
            <Skeleton className="h-44 w-full rounded-2xl" />
          </div>
        </div>
      </div>
    );
  }

  if (carQuery.isError || !carQuery.data) {
    return (
      <div className="py-12">
        <EmptyState
          icon={<CarFront className="h-7 w-7" />}
          title="Объявление не найдено"
          description="Возможно, оно было удалено владельцем или скрыто."
          action={
            <Link to="/">
              <Button variant="primary">Вернуться в каталог</Button>
            </Link>
          }
        />
      </div>
    );
  }

  const car = carQuery.data;
  const title = getCarTitle(car);
  const statusMeta = CAR_STATUS_META[car.status];
  const isFavourite = favouriteIds.has(car.id);
  const canManage = Boolean(user && (user.id === car.sellerId || isAdmin));

  async function handleCopyLink() {
    try {
      await navigator.clipboard.writeText(window.location.href);
      toast.success('Ссылка скопирована');
    } catch {
      toast.error('Не удалось скопировать ссылку');
    }
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <button
          type="button"
          onClick={handleBack}
          className="inline-flex cursor-pointer items-center gap-2 text-sm font-semibold text-zinc-400 transition-colors hover:text-gold-300"
        >
          <ArrowLeft className="h-4 w-4" />
          Назад к каталогу
        </button>
        <div className="flex items-center gap-3 text-xs text-zinc-500">
          <span className="flex items-center gap-1">
            <Calendar className="h-3.5 w-3.5" />
            {formatDate(car.createdAtUtc)}
          </span>
          <span className="flex items-center gap-1">
            <Eye className="h-3.5 w-3.5" />
            {car.viewsCount} просмотров
          </span>
        </div>
      </div>

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        <div className="space-y-6 lg:col-span-8">
          <CarGallery images={car.images} title={title} />
          <CarSpecsCard car={car} />
        </div>

        <aside className="space-y-4 lg:col-span-4">
          <div className="sticky top-22 space-y-4">
            <Card className="border-gold-400/20 p-6">
              <div className="flex flex-wrap items-center gap-2">
                <Badge variant={statusMeta.badgeVariant}>{statusMeta.label}</Badge>
                {car.options.isTradable && <Badge variant="gold">Возможен обмен</Badge>}
                {car.options.isRegistered && <Badge variant="orange">На учёте</Badge>}
              </div>

              <h1 className="mt-3 text-2xl font-extrabold text-white">
                {title}, {car.prodYear}
              </h1>
              {car.generationName && (
                <p className="mt-1 text-sm text-zinc-400">{car.generationName}</p>
              )}

              <div className="mt-5 rounded-xl border border-gold-400/20 bg-obsidian-950/80 p-4">
                <p className="font-mono text-3xl font-extrabold text-gold-400">
                  {formatPrice(car.price)}
                </p>
                <div className="mt-2 flex flex-wrap gap-x-4 gap-y-1 font-mono text-xs text-zinc-400">
                  {CURRENCY_LIST.filter((c) => c.code !== currency).map((c) => (
                    <span key={c.code}>≈ {formatPrice(car.price, c.code)}</span>
                  ))}
                </div>
              </div>

              <div className="mt-4 flex gap-2.5">
                <Button
                  type="button"
                  variant={isFavourite ? 'primary' : 'secondary'}
                  className="flex-1"
                  leftIcon={<Heart className={isFavourite ? 'h-4 w-4 fill-current' : 'h-4 w-4'} />}
                  onClick={() =>
                    toggleFavourite.mutate({ carId: car.id, isCurrentlyFavourite: isFavourite })
                  }
                >
                  {isFavourite ? 'В избранном' : 'В избранное'}
                </Button>
                <Button
                  type="button"
                  variant="secondary"
                  size="icon"
                  onClick={handleCopyLink}
                  aria-label="Поделиться ссылкой"
                  title="Скопировать ссылку"
                >
                  <Share2 className="h-4 w-4" />
                </Button>
              </div>
            </Card>

            <SellerContactCard
              sellerName={car.sellerName}
              sellerPhone={car.sellerPhone}
              cityName={car.cityName}
              regionName={car.regionName}
            />

            {canManage && <CarManageActions carId={car.id} status={car.status} />}
          </div>
        </aside>
      </div>
    </div>
  );
}
