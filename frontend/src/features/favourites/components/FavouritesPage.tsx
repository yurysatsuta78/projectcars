import { useState } from 'react';
import { Link } from 'react-router-dom';
import { AnimatePresence, motion } from 'motion/react';
import { Heart } from 'lucide-react';
import { Button, CarCardSkeleton, EmptyState, Pagination } from '@/shared/ui';
import { useFavouritesList, useToggleFavourite } from '@/features/favourites/hooks/useFavourites';
import { CarCard } from '@/features/listings/components/CarCard';

export function FavouritesPage() {
  const [page, setPage] = useState(1);
  const query = useFavouritesList(page, 12);
  const toggleFavourite = useToggleFavourite();

  const items = query.data?.items ?? [];

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-extrabold text-white sm:text-3xl">Избранное</h1>
          <p className="mt-1 text-sm text-zinc-400">
            Сохранённые автомобили, за которыми вы следите
          </p>
        </div>
        {query.data && query.data.totalCount > 0 && (
          <div className="inline-flex items-center gap-2 rounded-full border border-gold-400/25 bg-gradient-to-r from-obsidian-900/90 to-ember-500/10 px-4 py-1.5 text-xs font-medium text-zinc-300 shadow-sm">
            <span className="h-1.5 w-1.5 rounded-full bg-gold-400" />
            <span>Всего:</span>
            <span className="text-sm font-bold text-gold-300 tabular-nums">
              {query.data.totalCount}
            </span>
          </div>
        )}
      </div>

      {query.isPending ? (
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {Array.from({ length: 6 }).map((_, idx) => (
            <CarCardSkeleton key={idx} />
          ))}
        </div>
      ) : items.length === 0 ? (
        <EmptyState
          icon={<Heart className="h-7 w-7" />}
          title="В избранном пока пусто"
          description="Нажимайте на сердечко на карточках автомобилей, чтобы не потерять понравившиеся варианты."
          action={
            <Link to="/">
              <Button variant="primary">Перейти в каталог</Button>
            </Link>
          }
        />
      ) : (
        <>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
            <AnimatePresence mode="popLayout">
              {items.map((car) => (
                <motion.div
                  key={car.id}
                  layout
                  initial={{ opacity: 0, scale: 0.96 }}
                  animate={{ opacity: 1, scale: 1 }}
                  exit={{ opacity: 0, scale: 0.92 }}
                  transition={{ duration: 0.2 }}
                >
                  <CarCard
                    car={car}
                    isFavourite
                    showStatusBadge
                    onToggleFavourite={(carId, isFav) =>
                      toggleFavourite.mutate({ carId, isCurrentlyFavourite: isFav })
                    }
                  />
                </motion.div>
              ))}
            </AnimatePresence>
          </div>

          {query.data && (
            <Pagination
              page={query.data.page}
              totalPages={query.data.totalPages}
              onPageChange={(nextPage) => {
                setPage(nextPage);
                window.scrollTo({ top: 0, behavior: 'smooth' });
              }}
            />
          )}
        </>
      )}
    </div>
  );
}
