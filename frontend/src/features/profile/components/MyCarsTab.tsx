import { useState } from 'react';
import { Link } from 'react-router-dom';
import {
  CarFront,
  CheckCircle2,
  Edit3,
  Eye,
  EyeOff,
  PlusCircle,
  Trash2,
} from 'lucide-react';
import { CAR_STATUS, CAR_STATUS_META } from '@/shared/config/carConstants';
import { useCurrency } from '@/shared/config/currency';
import { formatDate, formatMileage } from '@/shared/lib/formatters';
import {
  Badge,
  Button,
  Card,
  ConfirmDialog,
  EmptyState,
  Pagination,
  Skeleton,
} from '@/shared/ui';
import { useCarStatusActions } from '@/features/listings/hooks/useCarMutations';
import { useMyCars } from '@/features/listings/hooks/useCarsQueries';
import { getCarMainImage, getCarTitle, type Car } from '@/features/listings/types/carTypes';

export function MyCarsTab() {
  const [page, setPage] = useState(1);
  const [deletingCar, setDeletingCar] = useState<Car | null>(null);

  const query = useMyCars(page, 10);
  const { formatPrice } = useCurrency();
  const { hideMutation, unhideMutation, markSoldMutation, deleteMutation } = useCarStatusActions();

  if (query.isPending) {
    return (
      <div className="space-y-3">
        {Array.from({ length: 4 }).map((_, idx) => (
          <Skeleton key={idx} className="h-28 w-full rounded-2xl" />
        ))}
      </div>
    );
  }

  const cars = query.data?.items ?? [];

  if (cars.length === 0) {
    return (
      <EmptyState
        icon={<CarFront className="h-7 w-7" />}
        title="У вас пока нет объявлений"
        description="Разместите свой автомобиль на площадке — это займёт пару минут."
        action={
          <Link to="/cars/new">
            <Button leftIcon={<PlusCircle className="h-4 w-4" />}>Подать объявление</Button>
          </Link>
        }
      />
    );
  }

  async function handleConfirmDelete() {
    if (!deletingCar) return;
    await deleteMutation.mutateAsync(deletingCar.id);
    setDeletingCar(null);
  }

  return (
    <div className="space-y-4">
      {cars.map((car) => {
        const mainImg = getCarMainImage(car);
        const statusMeta = CAR_STATUS_META[car.status];
        const title = getCarTitle(car);

        return (
          <Card key={car.id} className="flex flex-col gap-4 p-4 sm:flex-row sm:items-center">
            <Link
              to={`/cars/${car.id}`}
              className="relative aspect-[16/10] w-full shrink-0 overflow-hidden rounded-xl bg-obsidian-950 sm:w-44"
            >
              {mainImg ? (
                <img src={mainImg} alt={title} className="h-full w-full object-cover" />
              ) : (
                <div className="flex h-full w-full items-center justify-center text-zinc-600">
                  <CarFront className="h-8 w-8" />
                </div>
              )}
            </Link>

            <div className="min-w-0 flex-1 space-y-1.5">
              <div className="flex flex-wrap items-center gap-2">
                <Badge variant={statusMeta.badgeVariant}>{statusMeta.label}</Badge>
                <span className="text-xs text-zinc-500">
                  {formatDate(car.createdAtUtc)} · {car.viewsCount} просм.
                </span>
              </div>

              <Link
                to={`/cars/${car.id}`}
                className="block truncate text-lg font-bold text-white transition-colors hover:text-gold-300"
              >
                {title}, {car.prodYear}
              </Link>

              <p className="font-mono text-base font-extrabold text-gold-400">
                {formatPrice(car.price)}
              </p>

              <p className="truncate text-xs text-zinc-400">
                {formatMileage(car.mileage)} · {car.transmissionType} · {car.engineType} ·{' '}
                {car.cityName ?? 'Город не указан'}
              </p>
            </div>

            <div className="flex flex-wrap gap-2 sm:flex-col sm:items-stretch">
              <Link to={`/cars/${car.id}/edit`}>
                <Button
                  variant="secondary"
                  size="sm"
                  className="w-full"
                  leftIcon={<Edit3 className="h-3.5 w-3.5 text-gold-400" />}
                >
                  Изменить
                </Button>
              </Link>

              {car.status === CAR_STATUS.Active ? (
                <Button
                  variant="secondary"
                  size="sm"
                  leftIcon={<EyeOff className="h-3.5 w-3.5" />}
                  onClick={() => hideMutation.mutate(car.id)}
                >
                  Скрыть
                </Button>
              ) : (
                <Button
                  variant="secondary"
                  size="sm"
                  leftIcon={<Eye className="h-3.5 w-3.5 text-emerald-400" />}
                  onClick={() => unhideMutation.mutate(car.id)}
                >
                  Активировать
                </Button>
              )}

              {car.status !== CAR_STATUS.Sold && (
                <Button
                  variant="secondary"
                  size="sm"
                  leftIcon={<CheckCircle2 className="h-3.5 w-3.5 text-gold-400" />}
                  onClick={() => markSoldMutation.mutate(car.id)}
                >
                  Продано
                </Button>
              )}

              <Button
                variant="danger"
                size="sm"
                leftIcon={<Trash2 className="h-3.5 w-3.5" />}
                onClick={() => setDeletingCar(car)}
              >
                Удалить
              </Button>
            </div>
          </Card>
        );
      })}

      {query.data && (
        <Pagination
          page={query.data.page}
          totalPages={query.data.totalPages}
          onPageChange={setPage}
          className="pt-2"
        />
      )}

      <ConfirmDialog
        open={Boolean(deletingCar)}
        onClose={() => setDeletingCar(null)}
        onConfirm={handleConfirmDelete}
        title="Удалить объявление?"
        description={
          deletingCar
            ? `Вы уверены, что хотите удалить «${getCarTitle(deletingCar)}, ${deletingCar.prodYear}»?`
            : ''
        }
        confirmLabel="Удалить"
        isLoading={deleteMutation.isPending}
      />
    </div>
  );
}
