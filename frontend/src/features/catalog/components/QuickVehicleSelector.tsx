import { useMemo, useState } from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { Check, ChevronUp, Plus, RotateCw, Search, X } from 'lucide-react';
import { isApiError } from '@/shared/api/errors';
import { cn } from '@/shared/lib/cn';
import { Button, Skeleton } from '@/shared/ui';
import { useBrands, useGenerations, useModels } from '@/features/catalog/hooks/useCatalogQueries';
import type { Brand } from '@/features/catalog/types/catalogTypes';

const POPULAR_BRAND_ORDER = [
  'bmw',
  'volkswagen',
  'geely',
  'audi',
  'mercedes-benz',
  'toyota',
  'hyundai',
  'renault',
  'skoda',
  'kia',
  'nissan',
  'ford',
  'honda',
  'mazda',
  'lexus',
  'opel',
  'peugeot',
  'porsche',
  'tesla',
  'mitsubishi',
];

const COLLAPSED_BRAND_SLOTS = 9;
const EXPAND_EASE = [0.22, 1, 0.36, 1] as const;

export interface QuickVehicleSelectorProps {
  selectedBrandId?: string;
  selectedModelId?: string;
  selectedGenerationId?: string;
  onSelectBrand: (brandId?: string) => void;
  onSelectModel: (modelId?: string) => void;
  onSelectGeneration: (generationId?: string) => void;
}

function getBrandPriority(name: string): number {
  const idx = POPULAR_BRAND_ORDER.indexOf(name.trim().toLowerCase());
  return idx === -1 ? POPULAR_BRAND_ORDER.length : idx;
}

interface BrandLogoTileProps {
  brand: Brand;
  isSelected: boolean;
  onSelect: () => void;
}

function BrandLogoTile({ brand, isSelected, onSelect }: BrandLogoTileProps) {
  const [imgFailed, setImgFailed] = useState(false);

  return (
    <motion.button
      type="button"
      layout="position"
      initial={{ opacity: 0, scale: 0.86 }}
      animate={{ opacity: 1, scale: 1 }}
      exit={{ opacity: 0, scale: 0.82 }}
      whileHover={{ y: -2 }}
      whileTap={{ scale: 0.97 }}
      transition={{
        layout: { type: 'spring', stiffness: 460, damping: 34 },
        opacity: { duration: 0.16 },
        scale: { duration: 0.18, ease: EXPAND_EASE },
      }}
      onClick={onSelect}
      aria-pressed={isSelected}
      className={cn(
        'group relative flex h-[84px] cursor-pointer flex-col items-center justify-center gap-1.5 rounded-xl border px-2 py-2.5 transition-colors duration-150 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ember-500/70',
        isSelected
          ? 'border-gold-400/75 bg-gradient-to-b from-gold-300/18 to-gold-500/8 backdrop-blur-sm shadow-[inset_0_1px_0_rgba(255,248,220,0.22),0_0_20px_-6px_rgba(245,185,66,0.42)]'
          : 'border-white/8 bg-obsidian-950/75 hover:border-white/20 hover:bg-obsidian-850/90',
      )}
    >
      {isSelected && (
        <motion.span
          initial={{ scale: 0 }}
          animate={{ scale: 1 }}
          transition={{ type: 'spring', stiffness: 550, damping: 28 }}
          className="absolute -top-1.5 -right-1.5 flex h-5 w-5 items-center justify-center rounded-full border border-gold-200/70 bg-gold-400 text-obsidian-950 shadow-md shadow-gold-500/40"
        >
          <Check className="h-3 w-3 stroke-[3]" />
        </motion.span>
      )}

      <div className="flex h-8 w-10 items-center justify-center">
        {brand.imageUrl && !imgFailed ? (
          <img
            src={brand.imageUrl}
            alt={brand.name}
            loading="lazy"
            onError={() => setImgFailed(true)}
            className={cn(
              'max-h-8 max-w-10 object-contain transition-all duration-150',
              isSelected
                ? 'scale-105 opacity-100 brightness-110'
                : 'opacity-80 group-hover:scale-105 group-hover:opacity-100',
            )}
          />
        ) : (
          <span className="text-xs font-extrabold tracking-wide text-zinc-300">
            {brand.name.slice(0, 3).toUpperCase()}
          </span>
        )}
      </div>

      <span
        className={cn(
          'max-w-full truncate text-[11px] font-semibold transition-colors',
          isSelected ? 'text-ember-300' : 'text-zinc-400 group-hover:text-zinc-100',
        )}
      >
        {brand.name}
      </span>
    </motion.button>
  );
}

export function QuickVehicleSelector({
  selectedBrandId,
  selectedModelId,
  selectedGenerationId,
  onSelectBrand,
  onSelectModel,
  onSelectGeneration,
}: QuickVehicleSelectorProps) {
  const [showAllBrands, setShowAllBrands] = useState(false);
  const [brandSearch, setBrandSearch] = useState('');

  const brandsQuery = useBrands();
  const modelsQuery = useModels(selectedBrandId, Boolean(selectedBrandId));
  const generationsQuery = useGenerations(selectedModelId, Boolean(selectedModelId));

  const sortedBrands = useMemo(() => {
    const raw = brandsQuery.data ?? [];
    return [...raw].sort((a, b) => {
      const pa = getBrandPriority(a.name);
      const pb = getBrandPriority(b.name);
      if (pa !== pb) return pa - pb;
      return a.name.localeCompare(b.name);
    });
  }, [brandsQuery.data]);

  const selectedBrand = useMemo(
    () => sortedBrands.find((b) => b.id === selectedBrandId),
    [sortedBrands, selectedBrandId],
  );

  const selectedModel = useMemo(
    () => (modelsQuery.data ?? []).find((m) => m.id === selectedModelId),
    [modelsQuery.data, selectedModelId],
  );

  const primaryBrands = useMemo(() => {
    const top = sortedBrands.slice(0, COLLAPSED_BRAND_SLOTS);
    if (!showAllBrands && selectedBrand && !top.some((b) => b.id === selectedBrand.id)) {
      return [...top.slice(0, COLLAPSED_BRAND_SLOTS - 1), selectedBrand];
    }
    return top;
  }, [sortedBrands, showAllBrands, selectedBrand]);

  const normalizedQuery = brandSearch.trim().toLowerCase();
  const isSearchingBrands = showAllBrands && normalizedQuery.length > 0;

  const displayedBrands = useMemo(() => {
    if (!showAllBrands) {
      return primaryBrands;
    }
    if (!normalizedQuery) {
      return sortedBrands;
    }
    return sortedBrands.filter((b) => b.name.toLowerCase().includes(normalizedQuery));
  }, [showAllBrands, primaryBrands, sortedBrands, normalizedQuery]);

  const hasMoreBrands = sortedBrands.length > COLLAPSED_BRAND_SLOTS;

  function handleCollapseBrands() {
    setShowAllBrands(false);
    setBrandSearch('');
  }

  if (brandsQuery.isPending) {
    return (
      <section id="catalog-quick-select" className="space-y-2.5">
        <div className="flex items-center justify-between">
          <h2 className="text-[11px] font-bold tracking-[0.14em] text-zinc-400 uppercase">
            Быстрый выбор
          </h2>
        </div>
        <div className="surface-card rounded-2xl p-4 sm:p-5">
          <div className="space-y-3">
            <div className="flex min-h-8 items-center">
              <p className="text-xs font-semibold text-zinc-300">1. Выберите марку:</p>
            </div>
            <div className="grid grid-cols-3 gap-2.5 pt-0.5 sm:grid-cols-5 lg:grid-cols-10">
              {Array.from({ length: 10 }).map((_, idx) => (
                <Skeleton key={idx} className="h-[84px] rounded-xl" />
              ))}
            </div>
          </div>
        </div>
      </section>
    );
  }

  if (brandsQuery.isError) {
    const isRateLimited = isApiError(brandsQuery.error) && brandsQuery.error.status === 429;
    return (
      <section id="catalog-quick-select" className="space-y-2.5">
        <h2 className="text-[11px] font-bold tracking-[0.14em] text-zinc-400 uppercase">
          Быстрый выбор
        </h2>
        <div className="surface-card rounded-2xl p-4 sm:p-5">
          <div className="space-y-3">
            <div className="flex min-h-8 items-center">
              <p className="text-xs font-semibold text-zinc-300">1. Выберите марку:</p>
            </div>
            <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-white/8 bg-obsidian-950/60 px-4 py-3">
              <p className="text-xs text-zinc-400">
                {isRateLimited
                  ? 'Слишком много запросов к серверу. Подождите пару секунд и попробуйте снова.'
                  : 'Не удалось загрузить список марок.'}
              </p>
              <Button
                type="button"
                variant="secondary"
                size="sm"
                leftIcon={<RotateCw className="h-3.5 w-3.5" />}
                onClick={() => void brandsQuery.refetch()}
              >
                Повторить
              </Button>
            </div>
          </div>
        </div>
      </section>
    );
  }

  if (sortedBrands.length === 0) {
    return null;
  }

  return (
    <section id="catalog-quick-select" className="space-y-2.5">
      <div className="flex items-center justify-between">
        <h2 className="text-[11px] font-bold tracking-[0.14em] text-zinc-400 uppercase">
          Быстрый выбор
        </h2>
        {selectedBrandId && (
          <button
            type="button"
            onClick={() => onSelectBrand(undefined)}
            className="inline-flex cursor-pointer items-center gap-1 text-xs font-semibold text-ember-400 transition-colors hover:text-ember-300"
          >
            <X className="h-3.5 w-3.5" />
            Сбросить выбор
          </button>
        )}
      </div>

      <div className="surface-card rounded-2xl p-4 sm:p-5">
        {/* Step 1: Brand — constant min-h-8 header prevents vertical jump on toggle */}
        <div className="space-y-3">
          <div className="flex min-h-8 flex-wrap items-center justify-between gap-2">
            <p className="text-xs font-semibold text-zinc-300">1. Выберите марку:</p>

            <AnimatePresence initial={false}>
              {showAllBrands && (
                <motion.div
                  key="brand-search-controls"
                  initial={{ opacity: 0, x: 10 }}
                  animate={{ opacity: 1, x: 0 }}
                  exit={{ opacity: 0, x: 10 }}
                  transition={{ duration: 0.2, ease: EXPAND_EASE }}
                  className="flex w-full items-center gap-2 sm:w-auto"
                >
                  <div className="relative flex-1 sm:w-56 sm:flex-none">
                    <Search className="pointer-events-none absolute top-1/2 left-3 h-3.5 w-3.5 -translate-y-1/2 text-zinc-500" />
                    <input
                      type="text"
                      value={brandSearch}
                      onChange={(e) => setBrandSearch(e.target.value)}
                      placeholder="Поиск марки..."
                      className="h-8 w-full rounded-lg border border-white/10 bg-obsidian-950/90 pr-7 pl-8 text-xs text-white placeholder:text-zinc-500 focus:border-ember-500/70 focus:outline-none"
                    />
                    {brandSearch && (
                      <button
                        type="button"
                        onClick={() => setBrandSearch('')}
                        aria-label="Очистить поиск марки"
                        className="absolute top-1/2 right-2 -translate-y-1/2 cursor-pointer text-zinc-500 hover:text-zinc-200"
                      >
                        <X className="h-3.5 w-3.5" />
                      </button>
                    )}
                  </div>
                  <button
                    type="button"
                    onClick={handleCollapseBrands}
                    className="inline-flex h-8 shrink-0 cursor-pointer items-center gap-1 rounded-lg border border-white/10 bg-obsidian-950/75 px-2.5 text-xs font-semibold text-zinc-300 transition-colors hover:border-ember-500/50 hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ember-500/70"
                  >
                    <ChevronUp className="h-3.5 w-3.5 text-ember-400" />
                    Свернуть
                  </button>
                </motion.div>
              )}
            </AnimatePresence>
          </div>

          <div className="relative min-h-[86px]">
            <div className="grid grid-cols-3 gap-2.5 pt-0.5 sm:grid-cols-5 lg:grid-cols-10">
              <AnimatePresence mode="popLayout" initial={false}>
                {displayedBrands.map((brand) => (
                  <BrandLogoTile
                    key={brand.id}
                    brand={brand}
                    isSelected={selectedBrandId === brand.id}
                    onSelect={() =>
                      onSelectBrand(selectedBrandId === brand.id ? undefined : brand.id)
                    }
                  />
                ))}

                {hasMoreBrands && !showAllBrands && (
                  <motion.button
                    key="expand-all-brands"
                    layout="position"
                    type="button"
                    initial={{ opacity: 0, scale: 0.88 }}
                    animate={{ opacity: 1, scale: 1 }}
                    exit={{ opacity: 0, scale: 0.85 }}
                    whileHover={{ y: -2 }}
                    whileTap={{ scale: 0.97 }}
                    transition={{ duration: 0.16, ease: EXPAND_EASE }}
                    onClick={() => setShowAllBrands(true)}
                    className="flex h-[84px] cursor-pointer flex-col items-center justify-center gap-1.5 rounded-xl border border-dashed border-white/15 bg-obsidian-950/40 px-2 py-2.5 text-zinc-400 transition-colors hover:border-ember-400/50 hover:bg-obsidian-850/70 hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ember-500/70"
                  >
                    <Plus className="h-5 w-5" />
                    <span className="text-[11px] font-semibold">Все марки</span>
                  </motion.button>
                )}
              </AnimatePresence>
            </div>

            <AnimatePresence initial={false}>
              {isSearchingBrands && displayedBrands.length === 0 && (
                <motion.div
                  key="filtered-empty"
                  initial={{ opacity: 0, y: 4 }}
                  animate={{ opacity: 1, y: 0 }}
                  exit={{ opacity: 0, y: -4 }}
                  transition={{ duration: 0.16, ease: EXPAND_EASE }}
                  className="pointer-events-none absolute inset-0 flex items-center justify-center"
                >
                  <p className="text-center text-xs text-zinc-500">
                    Марка «{brandSearch}» не найдена
                  </p>
                </motion.div>
              )}
            </AnimatePresence>
          </div>
        </div>

        {/* Step 2: Model */}
        <AnimatePresence initial={false}>
          {selectedBrand && (
            <motion.div
              key="step-model"
              initial={{ height: 0, opacity: 0 }}
              animate={{ height: 'auto', opacity: 1 }}
              exit={{ height: 0, opacity: 0 }}
              transition={{ duration: 0.22, ease: EXPAND_EASE }}
              className="overflow-hidden"
            >
              <div className="pt-5">
                <div className="flex flex-col gap-2.5 border-t border-white/8 pt-4 sm:flex-row sm:items-start sm:gap-4">
                  <span className="shrink-0 pt-1 text-xs font-semibold text-zinc-300 sm:min-w-[130px]">
                    2. Модель {selectedBrand.name}:
                  </span>

                <div className="flex flex-1 flex-wrap items-center gap-2">
                  {modelsQuery.isPending ? (
                    Array.from({ length: 5 }).map((_, idx) => (
                      <Skeleton key={idx} className="h-7 w-20 rounded-full" />
                    ))
                  ) : (modelsQuery.data ?? []).length === 0 ? (
                    <span className="pt-1 text-xs text-zinc-500">
                      Для марки {selectedBrand.name} модели пока не добавлены
                    </span>
                  ) : (
                    (modelsQuery.data ?? []).map((model) => {
                      const active = selectedModelId === model.id;
                      return (
                        <button
                          key={model.id}
                          type="button"
                          onClick={() => onSelectModel(active ? undefined : model.id)}
                          className={cn(
                            'cursor-pointer rounded-full border px-3.5 py-1 text-xs font-semibold transition-all duration-150',
                            active
                              ? 'border-gold-300/60 bg-gradient-to-b from-gold-300/22 to-gold-500/12 backdrop-blur-sm text-gold-100 shadow-[inset_0_1px_0_rgba(255,248,220,0.24),0_0_14px_-4px_rgba(245,185,66,0.45)]'
                              : 'border-white/10 bg-obsidian-950/70 text-zinc-300 hover:border-white/25 hover:text-white',
                          )}
                        >
                          {model.name}
                        </button>
                      );
                    })
                  )}
                </div>
                </div>
              </div>
            </motion.div>
          )}
        </AnimatePresence>

        {/* Step 3: Generation */}
        <AnimatePresence initial={false}>
          {selectedModel && (
            <motion.div
              key="step-generation"
              initial={{ height: 0, opacity: 0 }}
              animate={{ height: 'auto', opacity: 1 }}
              exit={{ height: 0, opacity: 0 }}
              transition={{ duration: 0.22, ease: EXPAND_EASE }}
              className="overflow-hidden"
            >
              <div className="pt-5">
                <div className="flex flex-col gap-2.5 border-t border-white/8 pt-4 sm:flex-row sm:items-start sm:gap-4">
                  <span className="shrink-0 pt-1 text-xs font-semibold text-zinc-300 sm:min-w-[130px]">
                    3. Поколение {selectedModel.name}:
                  </span>

                <div className="flex flex-1 flex-wrap items-center gap-2">
                  {generationsQuery.isPending ? (
                    Array.from({ length: 4 }).map((_, idx) => (
                      <Skeleton key={idx} className="h-7 w-32 rounded-full" />
                    ))
                  ) : (generationsQuery.data ?? []).length === 0 ? (
                    <span className="pt-1 text-xs text-zinc-500">
                      Поколения пока не добавлены
                    </span>
                  ) : (
                    (generationsQuery.data ?? []).map((gen) => {
                      const active = selectedGenerationId === gen.id;
                      const years =
                        gen.startYear && gen.endYear
                          ? ` (${gen.startYear}–${gen.endYear})`
                          : gen.startYear
                            ? ` (${gen.startYear}–н.в.)`
                            : '';
                      return (
                        <button
                          key={gen.id}
                          type="button"
                          onClick={() => onSelectGeneration(active ? undefined : gen.id)}
                          className={cn(
                            'cursor-pointer rounded-full border px-3.5 py-1 text-xs font-semibold transition-all duration-150',
                            active
                              ? 'border-gold-300/60 bg-gradient-to-b from-gold-300/22 to-gold-500/12 backdrop-blur-sm text-gold-100 shadow-[inset_0_1px_0_rgba(255,248,220,0.24),0_0_14px_-4px_rgba(245,185,66,0.45)]'
                              : 'border-white/10 bg-obsidian-950/70 text-zinc-300 hover:border-white/25 hover:text-white',
                          )}
                        >
                          {gen.name}
                          {gen.restyling ? ' рест.' : ''}
                          {years}
                        </button>
                      );
                    })
                  )}
                </div>
                </div>
              </div>
            </motion.div>
          )}
        </AnimatePresence>
      </div>
    </section>
  );
}
