import { useState, type MouseEvent } from 'react';
import { Link } from 'react-router-dom';
import { motion } from 'motion/react';
import {
  Camera,
  CarFront,
  Cog,
  Eye,
  Fuel,
  Gauge,
  Heart,
  MapPin,
  Repeat,
} from 'lucide-react';
import { CAR_STATUS, CAR_STATUS_META } from '@/shared/config/carConstants';
import { useCurrency } from '@/shared/config/currency';
import { cn } from '@/shared/lib/cn';
import {
  formatEnginePower,
  formatEngineVolume,
  formatMileage,
  formatRelativeDate,
} from '@/shared/lib/formatters';
import { Badge, Card } from '@/shared/ui';
import { getCarMainImage, getCarTitle, type Car } from '@/features/listings/types/carTypes';

export interface CarCardProps {
  car: Car;
  isFavourite?: boolean;
  onToggleFavourite?: (carId: string, isCurrentlyFavourite: boolean) => void;
  showStatusBadge?: boolean;
}

export function CarCard({
  car,
  isFavourite = false,
  onToggleFavourite,
  showStatusBadge = false,
}: CarCardProps) {
  const { currency, formatPrice } = useCurrency();
  const [imageError, setImageError] = useState(false);

  const mainImage = getCarMainImage(car);
  const title = getCarTitle(car);
  const statusMeta = CAR_STATUS_META[car.status];
  const secondaryCurrency = currency === 'USD' ? 'BYN' : 'USD';

  function handleHeartClick(event: MouseEvent<HTMLButtonElement>) {
    event.preventDefault();
    event.stopPropagation();
    onToggleFavourite?.(car.id, isFavourite);
  }

  return (
    <Link to={`/cars/${car.id}`} className="group block h-full">
      <Card interactive className="flex h-full flex-col overflow-hidden">
        <div className="relative aspect-[16/10] w-full overflow-hidden bg-obsidian-950">
          {mainImage && !imageError ? (
            <img
              src={mainImage}
              alt={`${title} ${car.prodYear}`}
              loading="lazy"
              onError={() => setImageError(true)}
              className="h-full w-full object-cover transition-transform duration-300 group-hover:scale-105"
            />
          ) : (
            <div className="flex h-full w-full flex-col items-center justify-center gap-2 bg-gradient-to-br from-obsidian-900 to-obsidian-950 text-zinc-600">
              <CarFront className="h-10 w-10 text-zinc-700" />
              <span className="text-xs font-medium">Нет фото</span>
            </div>
          )}

          <div className="pointer-events-none absolute inset-x-0 bottom-0 h-16 bg-gradient-to-t from-obsidian-950/90 to-transparent" />

          <div className="absolute top-3 left-3 flex flex-wrap gap-1.5">
            {(showStatusBadge || car.status !== CAR_STATUS.Active) && (
              <Badge variant={statusMeta.badgeVariant}>{statusMeta.label}</Badge>
            )}
            {car.options.isTradable && (
              <Badge variant="gold" className="backdrop-blur-md">
                <Repeat className="h-3 w-3" />
                Обмен
              </Badge>
            )}
          </div>

          {onToggleFavourite && (
            <motion.button
              type="button"
              whileTap={{ scale: 0.8 }}
              onClick={handleHeartClick}
              aria-label={isFavourite ? 'Убрать из избранного' : 'Добавить в избранное'}
              aria-pressed={isFavourite}
              className={cn(
                'absolute top-3 right-3 flex h-9 w-9 cursor-pointer items-center justify-center rounded-full border backdrop-blur-md transition-colors duration-150',
                isFavourite
                  ? 'border-ember-400/60 bg-ember-500/90 text-white shadow-lg shadow-ember-600/30'
                  : 'border-white/15 bg-obsidian-950/70 text-zinc-200 hover:border-gold-400/50 hover:text-gold-300',
              )}
            >
              <motion.span
                key={isFavourite ? 'fav-on' : 'fav-off'}
                initial={false}
                animate={{ scale: isFavourite ? [1, 1.28, 1] : 1 }}
                transition={{ duration: 0.25 }}
                className="flex items-center justify-center"
              >
                <Heart className={cn('h-4 w-4', isFavourite && 'fill-current')} />
              </motion.span>
            </motion.button>
          )}

          {car.images.length > 0 && (
            <div className="absolute right-3 bottom-2.5 flex items-center gap-1 rounded-lg bg-obsidian-950/80 px-2 py-0.5 text-[11px] font-semibold text-zinc-300 backdrop-blur-sm">
              <Camera className="h-3 w-3 text-gold-400" />
              {car.images.length}
            </div>
          )}
        </div>

        <div className="flex flex-1 flex-col p-4">
          <div className="flex items-start justify-between gap-2">
            <div className="min-w-0">
              <h3 className="truncate text-base font-bold text-white transition-colors group-hover:text-gold-300">
                {title}
              </h3>
              {car.generationName && (
                <p className="truncate text-xs text-zinc-400">{car.generationName}</p>
              )}
            </div>
            <span className="shrink-0 rounded-lg border border-white/10 bg-obsidian-900 px-2 py-0.5 font-mono text-xs font-semibold text-zinc-200">
              {car.prodYear}
            </span>
          </div>

          <div className="mt-3 flex items-baseline gap-2.5">
            <span className="font-mono text-xl font-extrabold tracking-tight text-gold-400">
              {formatPrice(car.price)}
            </span>
            <span className="font-mono text-xs text-zinc-500">
              ≈ {formatPrice(car.price, secondaryCurrency)}
            </span>
          </div>

          <div className="mt-3.5 grid grid-cols-2 gap-x-3 gap-y-1.5 border-t border-white/8 pt-3 text-xs text-zinc-300">
            <div className="flex items-center gap-1.5 truncate">
              <Fuel className="h-3.5 w-3.5 shrink-0 text-ember-400" />
              <span className="truncate">
                {formatEngineVolume(car.engineVolume, car.engineType)}, {car.engineType}
              </span>
            </div>
            <div className="flex items-center gap-1.5 truncate">
              <Gauge className="h-3.5 w-3.5 shrink-0 text-ember-400" />
              <span className="truncate">{formatMileage(car.mileage)}</span>
            </div>
            <div className="flex items-center gap-1.5 truncate">
              <Cog className="h-3.5 w-3.5 shrink-0 text-gold-400" />
              <span className="truncate">{car.transmissionType}</span>
            </div>
            <div className="flex items-center gap-1.5 truncate text-zinc-400">
              <span className="truncate">{formatEnginePower(car.enginePower)}</span>
            </div>
          </div>

          <div className="mt-auto flex items-center justify-between gap-2 pt-3.5 text-[11px] text-zinc-500">
            <span className="flex items-center gap-1 truncate">
              <MapPin className="h-3.5 w-3.5 shrink-0 text-zinc-400" />
              <span className="truncate">{car.cityName ?? 'Город не указан'}</span>
            </span>
            <span className="flex shrink-0 items-center gap-2.5">
              <span className="flex items-center gap-1">
                <Eye className="h-3 w-3" />
                {car.viewsCount}
              </span>
              <span>{formatRelativeDate(car.createdAtUtc)}</span>
            </span>
          </div>
        </div>
      </Card>
    </Link>
  );
}
