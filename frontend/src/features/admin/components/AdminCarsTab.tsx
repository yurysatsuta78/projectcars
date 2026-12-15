import { useState } from 'react';
import { Link } from 'react-router-dom';
import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { CarFront, CheckCircle2, Eye, EyeOff, Trash2 } from 'lucide-react';
import {
  CAR_STATUS,
  CAR_STATUS_META,
  type CarStatusValue,
} from '@/shared/config/carConstants';
import { useCurrency } from '@/shared/config/currency';
import { formatDate } from '@/shared/lib/formatters';
import {
  Badge,
  Button,
  Card,
  ConfirmDialog,
  EmptyState,
  Pagination,
  Select,
  Skeleton,
} from '@/shared/ui';
import { adminApi } from '@/features/admin/api/adminApi';
import { useCarStatusActions } from '@/features/listings/hooks/useCarMutations';
import { getCarMainImage, getCarTitle, type Car } from '@/features/listings/types/carTypes';

export function AdminCarsTab() {
  const [statusFilter, setStatusFilter] = useState<string>('');
  const [page, setPage] = useState(1);
  const [deletingCar, setDeletingCar] = useState<Car | null>(null);

  const parsedStatus: CarStatusValue | undefined =
    statusFilter === '' ? undefined : (Number(statusFilter) as CarStatusValue);

  const query = useQuery({
    queryKey: ['admin', 'cars', parsedStatus, page],
    queryFn: ({ signal }) => adminApi.getCars(parsedStatus, page, 12, signal),
    placeholderData: keepPreviousData,
  });

  const { formatPrice } = useCurrency();
  const { hideMutation, unhideMutation, markSoldMutation, deleteMutation } = useCarStatusActions();

  async function handleDelete() {
    if (!deletingCar) return;
    await deleteMutation.mutateAsync(deletingCar.id);
    setDeletingCar(null);
  }

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <p className="text-sm text-zinc-400">
          Всего в выборке:{' '}
          <span className="font-mono font-bold text-gold-300">
            {query.data?.totalCount ?? '…'}
          </span>
        </p>
        <div className="w-56">
          <Select
            aria-label="Фильтр по статусу"
            placeholder="Все статусы"
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value);
              setPage(1);
            }}
            options={[
              { value: String(CAR_STATUS.Active), label: 'Активные' },
              { value: String(CAR_STATUS.Hidden), label: 'Скрытые' },
              { value: String(CAR_STATUS.Sold), label: 'Проданные' },
            ]}
          />
        </div>
      </div>

      {query.isPending ? (
        <div className="space-y-3">
          {Array.from({ length: 4 }).map((_, idx) => (
            <Skeleton key={idx} className="h-24 w-full rounded-2xl" />
          ))}
        </div>
      ) : (query.data?.items.length ?? 0) === 0 ? (
        <EmptyState
          icon={<CarFront className="h-7 w-7" />}
          title="Объявлений нет"
          description="По выбранному статусу объявлений не найдено."
        />
      ) : (
        <div className="space-y-3">
          {query.data?.items.map((car) => {
            const img = getCarMainImage(car);
            const title = getCarTitle(car);
            const meta = CAR_STATUS_META[car.status];

            return (
              <Card key={car.id} className="flex flex-col gap-4 p-4 md:flex-row md:items-center">
                <Link
                  to={`/cars/${car.id}`}
                  className="h-20 w-32 shrink-0 overflow-hidden rounded-xl bg-obsidian-950"
                >
                  {img ? (
                    <img src={img} alt={title} className="h-full w-full object-cover" />
                  ) : (
                    <div className="flex h-full w-full items-center justify-center text-zinc-600">
                      <CarFront className="h-6 w-6" />
                    </div>
                  )}
                </Link>

                <div className="min-w-0 flex-1 space-y-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <Badge variant={meta.badgeVariant}>{meta.label}</Badge>
                    <Link
                      to={`/cars/${car.id}`}
                      className="truncate font-bold text-white hover:text-gold-300"
                    >
                      {title}, {car.prodYear}
                    </Link>
                    <span className="font-mono text-sm font-bold text-gold-400">
                      {formatPrice(car.price)}
                    </span>
                  </div>
                  <p className="text-xs text-zinc-400">
                    Продавец: {car.sellerName || '—'} ({car.sellerPhone || '—'}) ·{' '}
                    {car.cityName || '—'} · {formatDate(car.createdAtUtc)}
                  </p>
                </div>

                <div className="flex flex-wrap gap-2">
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
                      Показать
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
        </div>
      )}

      {query.data && (
        <Pagination
          page={query.data.page}
          totalPages={query.data.totalPages}
          onPageChange={setPage}
        />
      )}

      <ConfirmDialog
        open={Boolean(deletingCar)}
        onClose={() => setDeletingCar(null)}
        onConfirm={handleDelete}
        title="Удалить объявление?"
        description={
          deletingCar
            ? `Объявление «${getCarTitle(deletingCar)}» будет удалено безвозвратно.`
            : ''
        }
        confirmLabel="Удалить"
        isLoading={deleteMutation.isPending}
      />
    </div>
  );
}
