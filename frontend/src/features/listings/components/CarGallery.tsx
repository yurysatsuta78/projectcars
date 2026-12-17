import { useEffect, useMemo, useState } from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { CarFront, ChevronLeft, ChevronRight, Maximize2, X } from 'lucide-react';
import { cn } from '@/shared/lib/cn';
import type { CarImage } from '@/features/listings/types/carTypes';

export interface CarGalleryProps {
  images: CarImage[];
  title: string;
}

const SLIDE_OFFSET_PX = 40;

const slideVariants = {
  enter: (direction: number) => ({
    x: direction >= 0 ? SLIDE_OFFSET_PX : -SLIDE_OFFSET_PX,
    opacity: 0,
  }),
  center: {
    x: 0,
    opacity: 1,
  },
  exit: (direction: number) => ({
    x: direction >= 0 ? -SLIDE_OFFSET_PX : SLIDE_OFFSET_PX,
    opacity: 0,
  }),
};

export function CarGallery({ images, title }: CarGalleryProps) {
  const sortedImages = useMemo(
    () =>
      [...images].sort((a, b) => {
        if (a.isMain !== b.isMain) return a.isMain ? -1 : 1;
        return a.sortOrder - b.sortOrder;
      }),
    [images],
  );

  const [[activeIndex, direction], setSlide] = useState<[number, number]>([0, 1]);
  const [lightboxOpen, setLightboxOpen] = useState(false);

  const safeIndex = Math.min(activeIndex, Math.max(0, sortedImages.length - 1));
  const currentImage = sortedImages[safeIndex];

  const paginate = (delta: number) => {
    if (sortedImages.length <= 1) return;
    setSlide(([prev]) => {
      const clampedPrev = Math.min(prev, sortedImages.length - 1);
      const next = (clampedPrev + delta + sortedImages.length) % sortedImages.length;
      return [next, delta];
    });
  };

  const selectIndex = (targetIdx: number) => {
    setSlide(([prev]) => {
      const clampedPrev = Math.min(prev, Math.max(0, sortedImages.length - 1));
      return [targetIdx, targetIdx >= clampedPrev ? 1 : -1];
    });
  };

  useEffect(() => {
    if (!lightboxOpen) return;

    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setLightboxOpen(false);
      if (event.key === 'ArrowLeft' && sortedImages.length > 1) {
        event.preventDefault();
        setSlide(([prev]) => {
          const clampedPrev = Math.min(prev, sortedImages.length - 1);
          return [(clampedPrev - 1 + sortedImages.length) % sortedImages.length, -1];
        });
      }
      if (event.key === 'ArrowRight' && sortedImages.length > 1) {
        event.preventDefault();
        setSlide(([prev]) => {
          const clampedPrev = Math.min(prev, sortedImages.length - 1);
          return [(clampedPrev + 1) % sortedImages.length, 1];
        });
      }
    };

    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    window.addEventListener('keydown', onKeyDown);

    return () => {
      document.body.style.overflow = previousOverflow;
      window.removeEventListener('keydown', onKeyDown);
    };
  }, [lightboxOpen, sortedImages.length]);

  if (!currentImage) {
    return (
      <div className="surface-card flex aspect-[16/10] w-full flex-col items-center justify-center gap-3 rounded-2xl text-zinc-500">
        <CarFront className="h-14 w-14 text-zinc-700" />
        <p className="text-sm font-medium">Фотографии не загружены</p>
      </div>
    );
  }

  return (
    <div className="space-y-3">
      <div className="surface-card group relative aspect-[16/10] w-full overflow-hidden rounded-2xl bg-obsidian-950">
        <AnimatePresence mode="wait" initial={false} custom={direction}>
          <motion.img
            key={currentImage.id}
            custom={direction}
            variants={slideVariants}
            initial="enter"
            animate="center"
            exit="exit"
            transition={{ duration: 0.2, ease: [0.16, 1, 0.3, 1] }}
            src={currentImage.imageUrl}
            alt={`${title} — фото ${safeIndex + 1}`}
            onClick={() => setLightboxOpen(true)}
            className="h-full w-full cursor-zoom-in object-cover"
          />
        </AnimatePresence>

        {sortedImages.length > 1 && (
          <>
            <button
              type="button"
              onClick={() => paginate(-1)}
              aria-label="Предыдущее фото"
              className="absolute top-1/2 left-3 flex h-10 w-10 -translate-y-1/2 cursor-pointer items-center justify-center rounded-full border border-white/15 bg-obsidian-950/75 text-white backdrop-blur-md transition-all hover:border-gold-400/60 hover:text-gold-300"
            >
              <ChevronLeft className="h-5 w-5" />
            </button>
            <button
              type="button"
              onClick={() => paginate(1)}
              aria-label="Следующее фото"
              className="absolute top-1/2 right-3 flex h-10 w-10 -translate-y-1/2 cursor-pointer items-center justify-center rounded-full border border-white/15 bg-obsidian-950/75 text-white backdrop-blur-md transition-all hover:border-gold-400/60 hover:text-gold-300"
            >
              <ChevronRight className="h-5 w-5" />
            </button>
          </>
        )}

        <div className="absolute right-3 bottom-3 flex items-center gap-2">
          <span className="rounded-lg bg-obsidian-950/80 px-2.5 py-1 font-mono text-xs font-semibold text-zinc-200 backdrop-blur-md">
            {safeIndex + 1} / {sortedImages.length}
          </span>
          <button
            type="button"
            onClick={() => setLightboxOpen(true)}
            aria-label="Открыть на весь экран"
            className="flex h-8 w-8 cursor-pointer items-center justify-center rounded-lg bg-obsidian-950/80 text-zinc-200 backdrop-blur-md transition-colors hover:text-gold-300"
          >
            <Maximize2 className="h-4 w-4" />
          </button>
        </div>
      </div>

      {sortedImages.length > 1 && (
        <div className="flex gap-2.5 overflow-x-auto px-0.5 py-1">
          {sortedImages.map((img, idx) => {
            const isActive = idx === safeIndex;
            return (
              <button
                key={img.id}
                type="button"
                onClick={() => selectIndex(idx)}
                className={cn(
                  'relative h-16 w-24 shrink-0 cursor-pointer overflow-hidden rounded-xl transition-opacity',
                  isActive ? 'opacity-100' : 'opacity-60 hover:opacity-95',
                )}
              >
                <img
                  src={img.imageUrl}
                  alt={`${title} миниатюра ${idx + 1}`}
                  loading="lazy"
                  className="h-full w-full object-cover"
                />
                {isActive && (
                  <motion.span
                    layoutId="active-thumbnail-ring"
                    transition={{ type: 'spring', stiffness: 450, damping: 34 }}
                    className="pointer-events-none absolute inset-0 rounded-xl border-2 border-ember-500 ring-2 ring-gold-400/35 ring-inset"
                  />
                )}
              </button>
            );
          })}
        </div>
      )}

      <AnimatePresence>
        {lightboxOpen && (
          <motion.div
            key="lightbox"
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            transition={{ duration: 0.18 }}
            onClick={() => setLightboxOpen(false)}
            className="fixed inset-0 z-50 flex items-center justify-center bg-black/92 p-4 backdrop-blur-md"
          >
            <button
              type="button"
              onClick={() => setLightboxOpen(false)}
              aria-label="Закрыть просмотр"
              className="absolute top-5 right-5 flex h-11 w-11 cursor-pointer items-center justify-center rounded-full border border-white/15 bg-obsidian-900/90 text-white transition-colors hover:border-gold-400/50 hover:text-gold-300"
            >
              <X className="h-5 w-5" />
            </button>

            {sortedImages.length > 1 && (
              <>
                <button
                  type="button"
                  onClick={(e) => {
                    e.stopPropagation();
                    paginate(-1);
                  }}
                  aria-label="Предыдущее фото"
                  className="absolute left-4 flex h-12 w-12 cursor-pointer items-center justify-center rounded-full border border-white/15 bg-obsidian-900/90 text-white hover:border-gold-400/50 hover:text-gold-300"
                >
                  <ChevronLeft className="h-6 w-6" />
                </button>
                <button
                  type="button"
                  onClick={(e) => {
                    e.stopPropagation();
                    paginate(1);
                  }}
                  aria-label="Следующее фото"
                  className="absolute right-4 flex h-12 w-12 cursor-pointer items-center justify-center rounded-full border border-white/15 bg-obsidian-900/90 text-white hover:border-gold-400/50 hover:text-gold-300"
                >
                  <ChevronRight className="h-6 w-6" />
                </button>
              </>
            )}

            <img
              src={currentImage.imageUrl}
              alt={title}
              onClick={(e) => e.stopPropagation()}
              className="max-h-[88vh] max-w-[92vw] rounded-xl object-contain"
            />
          </motion.div>
        )}
      </AnimatePresence>
    </div>
  );
}
