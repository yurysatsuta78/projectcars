import { memo, useState, type MouseEvent } from 'react';
import { Link } from 'react-router-dom';
import { motion } from 'motion/react';
import { Camera, CarFront, Eye, Heart, Repeat } from 'lucide-react';
import { prefetchRoute } from '@/app/routePrefetch';
import { CAR_STATUS, CAR_STATUS_META } from '@/shared/config/carConstants';
import { CURRENCY_LIST, useCurrency } from '@/shared/config/currency';
import { cn } from '@/shared/lib/cn';
import {
  formatEnginePower,
  formatEngineVolume,
  formatMileage,
  formatRelativeDate,
} from '@/shared/lib/formatters';
import { Badge, Card } from '@/shared/ui';
import { getCarMainImage, getCarTitle, type Car } from '@/features/listings/types/carTypes';

export type CarCardViewMode = 'grid' | 'list';

export interface CarCardProps {
  car: Car;
  isFavourite?: boolean;
  onToggleFavourite?: (carId: string, isCurrentlyFavourite: boolean) => void;
  showStatusBadge?: boolean;
  viewMode?: CarCardViewMode;
}

function shortenTransmission(value: string): string {
  if (value === 'Автомат') return 'АКПП';
  if (value === 'Механика') return 'МКПП';
  return value;
}

function shortenDriveTrain(value: string): string {
  const lower = value.toLowerCase();
  if (lower.includes('полный')) return 'Полный';
  if (lower.includes('передний')) return 'Передний';
  if (lower.includes('задний')) return 'Задний';
  return value;
}

export const CarCard = memo(function CarCard({
  car,
  isFavourite = false,
  onToggleFavourite,
  showStatusBadge = false,
  viewMode = 'grid',
}: CarCardProps) {
  const { currency, formatPrice } = useCurrency();
  const [imageError, setImageError] = useState(false);

  const mainImage = getCarMainImage(car);
  const title = getCarTitle(car);
  const statusMeta = CAR_STATUS_META[car.status];
  const secondaryCurrencies = CURRENCY_LIST.filter((c) => c.code !== currency);

  const specSummary = [
    formatMileage(car.mileage),
    `${formatEngineVolume(car.engineVolume, car.engineType)} ${car.engineType.toLowerCase()} (${formatEnginePower(car.enginePower)})`,
    shortenTransmission(car.transmissionType),
    shortenDriveTrain(car.driveTrain),
  ].join(' · ');

  const isFromEurope = car.registrationCountry === 'ЕС';
  const isList = viewMode === 'list';

  function handleHeartClick(event: MouseEvent<HTMLButtonElement>) {
    event.preventDefault();
    event.stopPropagation();
    onToggleFavourite?.(car.id, isFavourite);
  }

  return (
    <Link
      to={`/cars/${car.id}`}
      onMouseEnter={() => prefetchRoute('carDetail')}
      onFocus={() => prefetchRoute('carDetail')}
      className="group block h-full"
    >
      <Card
        interactive
        className={cn(
          'flex h-full overflow-hidden',
          isList ? 'flex-col sm:flex-row' : 'flex-col',
        )}
      >
        <div
          className={cn(
            'relative isolate shrink-0 overflow-hidden bg-obsidian-950',
            isList ? 'aspect-[16/10] w-full sm:aspect-auto sm:w-64 lg:w-72' : 'aspect-[16/10] w-full',
          )}
        >
          {mainImage && !imageError ? (
            <img
              src={mainImage}
              alt={`${title} ${car.prodYear}`}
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

          <div className="pointer-events-none absolute inset-x-0 bottom-0 h-14 bg-gradient-to-t from-obsidian-950/85 to-transparent" />

          <div className="absolute top-2.5 left-2.5 flex flex-wrap gap-1.5">
            {(showStatusBadge || car.status !== CAR_STATUS.Active) && (
              <Badge variant={statusMeta.badgeVariant}>{statusMeta.label}</Badge>
            )}
            {car.options.isTradable && (
              <Badge variant="gold" className="bg-obsidian-950/85">
                <Repeat className="h-3 w-3" />
                Обмен
              </Badge>
            )}
          </div>

          {onToggleFavourite && (
            <motion.button
              type="button"
              whileTap={{ scale: 0.82 }}
              onClick={handleHeartClick}
              aria-label={isFavourite ? 'Убрать из избранного' : 'Добавить в избранное'}
              aria-pressed={isFavourite}
              className={cn(
                'absolute top-2.5 right-2.5 flex h-8 w-8 cursor-pointer items-center justify-center rounded-full border transition-colors duration-150',
                isFavourite
                  ? 'border-red-400/50 bg-obsidian-950/85 text-red-500 shadow-lg shadow-black/40'
                  : 'border-white/15 bg-obsidian-950/80 text-zinc-200 hover:border-white/35 hover:text-white',
              )}
            >
              <motion.span
                key={isFavourite ? 'fav-on' : 'fav-off'}
                initial={false}
                animate={{ scale: isFavourite ? [1, 1.28, 1] : 1 }}
                transition={{ duration: 0.24 }}
                className="flex items-center justify-center"
              >
                <Heart className={cn('h-4 w-4', isFavourite && 'fill-current')} />
              </motion.span>
            </motion.button>
          )}

          <div className="absolute right-2.5 bottom-2 flex items-center gap-1.5">
            {isFromEurope && (
              <span className="rounded-md border border-white/10 bg-obsidian-950/85 px-2 py-0.5 text-[10px] font-bold tracking-wider text-zinc-200 uppercase">
                Из Европы
              </span>
            )}
            {car.images.length > 0 && (
              <span className="flex items-center gap-1 rounded-md bg-obsidian-950/85 px-1.5 py-0.5 text-[10px] font-semibold text-zinc-300">
                <Camera className="h-3 w-3 text-gold-400" />
                {car.images.length}
              </span>
            )}
          </div>
        </div>

        <div
          className={cn(
            'flex flex-1 flex-col p-4',
            isList && 'sm:flex-row sm:items-stretch sm:justify-between sm:gap-5',
          )}
        >
          <div className={cn('flex min-w-0 flex-1 flex-col', isList && 'justify-between')}>
            <div>
              <h3 className="line-clamp-1 text-[15px] font-bold text-white transition-colors group-hover:text-gold-300">
                <span>{car.prodYear}</span>{' '}
                <span>{title}</span>
                {car.generationName && (
                  <span className="font-semibold text-zinc-300"> ({car.generationName})</span>
                )}
              </h3>

              <p className="mt-1 line-clamp-2 min-h-[2rem] text-xs leading-4 text-zinc-400" title={specSummary}>
                {specSummary}
              </p>

              {isList && car.description && (
                <p className="mt-2 line-clamp-2 text-xs leading-relaxed text-zinc-500">
                  {car.description}
                </p>
              )}
            </div>

            {!isList && (
              <div className="mt-2.5">
                <p className="text-lg font-extrabold tracking-tight text-gold-400 tabular-nums">
                  {formatPrice(car.price)}
                </p>
                <p className="mt-0.5 truncate text-[11px] text-zinc-400 tabular-nums">
                  ≈{' '}
                  {secondaryCurrencies
                    .map((item) => formatPrice(car.price, item.code))
                    .join(' / ')}
                </p>
              </div>
            )}

            <div
              className={cn(
                'flex items-center justify-between gap-2 text-[11px] text-zinc-400',
                isList ? 'mt-3 pt-2' : 'mt-auto pt-3',
              )}
            >
              <span className="truncate">
                <span className="font-medium text-zinc-300">{car.cityName ?? 'Город не указан'}</span>
                {' · '}
                <span>{formatRelativeDate(car.createdAtUtc)}</span>
              </span>
              <span className="flex shrink-0 items-center gap-1 text-zinc-400">
                <Eye className="h-3 w-3" />
                {car.viewsCount}
              </span>
            </div>
          </div>

          {isList && (
            <div className="mt-3 flex shrink-0 flex-col justify-between border-t border-white/8 pt-3 sm:mt-0 sm:w-44 sm:border-t-0 sm:border-l sm:pt-0 sm:pl-5 sm:text-right">
              <div>
                <p className="text-xl font-extrabold tracking-tight text-gold-400 tabular-nums">
                  {formatPrice(car.price)}
                </p>
                <div className="mt-1 space-y-0.5 text-[11px] text-zinc-400 tabular-nums">
                  {secondaryCurrencies.map((item) => (
                    <p key={item.code}>≈ {formatPrice(car.price, item.code)}</p>
                  ))}
                </div>
              </div>
              <span className="mt-3 inline-block text-xs font-semibold text-ember-400 transition-colors group-hover:text-ember-300">
                Подробнее →
              </span>
            </div>
          )}
        </div>
      </Card>
    </Link>
  );
});
