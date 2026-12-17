import { useMemo, useState } from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { Check, ChevronRight, ChevronUp, Plus, RotateCw, Search, X } from 'lucide-react';
import { isApiError } from '@/shared/api/errors';
import { cn } from '@/shared/lib/cn';
import { Button, Skeleton } from '@/shared/ui';
import { HorizontalScrollRow, useIsMobile } from '@/features/catalog/components/HorizontalScrollRow';
import { QuickChipSection, type QuickChipItem } from '@/features/catalog/components/QuickChipSection';
import { useBrands, useGenerations, useModels } from '@/features/catalog/hooks/useCatalogQueries';
import type { Brand, Generation } from '@/features/catalog/types/catalogTypes';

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
  activeModelCounts?: Record<string, number>;
  onSelectBrand: (brandId?: string) => void;
  onSelectModel: (modelId?: string) => void;
  onSelectGeneration: (generationId?: string) => void;
}

function getBrandPriority(name: string): number {
  const idx = POPULAR_BRAND_ORDER.indexOf(name.trim().toLowerCase());
  return idx === -1 ? POPULAR_BRAND_ORDER.length : idx;
}

function formatGenerationLabel(gen: Generation): string {
  const years =
    gen.startYear && gen.endYear
      ? ` (${gen.startYear}–${gen.endYear})`
      : gen.startYear
        ? ` (${gen.startYear}–н.в.)`
        : '';
  return `${gen.name}${gen.restyling ? ' рест.' : ''}${years}`;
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
        'group relative flex h-[64px] w-[78px] shrink-0 cursor-pointer flex-col items-center justify-center gap-1 rounded-xl border px-1.5 py-1.5 transition-colors duration-150 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ember-500/70 sm:h-[74px] sm:w-auto sm:gap-1 sm:px-2 sm:py-2',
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

      <div className="flex h-7 w-16 items-center justify-center sm:h-7 sm:w-[72px]">
        {brand.imageUrl && !imgFailed ? (
          <img
            src={brand.imageUrl}
            alt={brand.name}
            loading="lazy"
            onError={() => setImgFailed(true)}
            className={cn(
              'max-h-7 max-w-14 object-contain transition-all duration-150 sm:max-w-[68px]',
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
  activeModelCounts,
  onSelectBrand,
  onSelectModel,
  onSelectGeneration,
}: QuickVehicleSelectorProps) {
  const [showAllBrands, setShowAllBrands] = useState(false);
  const [brandSearch, setBrandSearch] = useState('');
  const isMobile = useIsMobile();
  const effectiveShowAllBrands = isMobile || showAllBrands;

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

  const selectedGeneration = useMemo(
    () => (generationsQuery.data ?? []).find((g) => g.id === selectedGenerationId),
    [generationsQuery.data, selectedGenerationId],
  );

  const modelChipItems = useMemo<QuickChipItem[]>(() => {
    const items = (modelsQuery.data ?? []).map((model) => ({
      id: model.id,
      label: model.name,
      count: activeModelCounts?.[model.name.trim().toLowerCase()],
    }));
    return items.sort((a, b) => {
      const ca = a.count ?? 0;
      const cb = b.count ?? 0;
      if (ca !== cb) return cb - ca;
      return a.label.localeCompare(b.label);
    });
  }, [modelsQuery.data, activeModelCounts]);

  const generationChipItems = useMemo<QuickChipItem[]>(() => {
    const sorted = [...(generationsQuery.data ?? [])].sort((a, b) => {
      const endA = a.endYear ?? (a.startYear ? 9999 : 0);
      const endB = b.endYear ?? (b.startYear ? 9999 : 0);
      if (endA !== endB) return endB - endA;
      const startA = a.startYear ?? 0;
      const startB = b.startYear ?? 0;
      if (startA !== startB) return startB - startA;
      return b.name.localeCompare(a.name);
    });
    return sorted.map((gen) => ({
      id: gen.id,
      label: formatGenerationLabel(gen),
    }));
  }, [generationsQuery.data]);

  const primaryBrands = useMemo(() => {
    const top = sortedBrands.slice(0, COLLAPSED_BRAND_SLOTS);
    if (!effectiveShowAllBrands && selectedBrand && !top.some((b) => b.id === selectedBrand.id)) {
      return [...top.slice(0, COLLAPSED_BRAND_SLOTS - 1), selectedBrand];
    }
    return top;
  }, [sortedBrands, effectiveShowAllBrands, selectedBrand]);

  const normalizedQuery = brandSearch.trim().toLowerCase();
  const isSearchingBrands = effectiveShowAllBrands && normalizedQuery.length > 0;

  const displayedBrands = useMemo(() => {
    if (!effectiveShowAllBrands) {
      return primaryBrands;
    }
    if (!normalizedQuery) {
      return sortedBrands;
    }
    return sortedBrands.filter((b) => b.name.toLowerCase().includes(normalizedQuery));
  }, [effectiveShowAllBrands, primaryBrands, sortedBrands, normalizedQuery]);

  const hasMoreBrands = sortedBrands.length > COLLAPSED_BRAND_SLOTS;

  function handleCollapseBrands() {
    setShowAllBrands(false);
    setBrandSearch('');
  }

  if (brandsQuery.isPending) {
    return (
      <section id="catalog-quick-select" className="space-y-1.5">
        <div className="flex items-center justify-between">
          <h2 className="text-[11px] font-bold tracking-[0.14em] text-zinc-400 uppercase">
            Быстрый выбор
          </h2>
        </div>
        <div className="surface-card rounded-2xl p-4 sm:p-5">
          <div className="space-y-3">
            <div className="flex min-h-8 items-center">
              <p className="text-xs font-semibold text-zinc-300">Выберите марку:</p>
            </div>
            <div className="flex gap-2 overflow-x-auto pt-1 pb-1.5 [scrollbar-width:none] [&::-webkit-scrollbar]:hidden sm:grid sm:grid-cols-5 sm:gap-2.5 sm:overflow-visible sm:pt-0.5 sm:pb-0 lg:grid-cols-10">
              {Array.from({ length: 10 }).map((_, idx) => (
                <Skeleton key={idx} className="h-[64px] w-[78px] shrink-0 rounded-xl sm:h-[74px] sm:w-auto" />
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
      <section id="catalog-quick-select" className="space-y-1.5">
        <h2 className="text-[11px] font-bold tracking-[0.14em] text-zinc-400 uppercase">
          Быстрый выбор
        </h2>
        <div className="surface-card rounded-2xl p-4 sm:p-5">
          <div className="space-y-3">
            <div className="flex min-h-8 items-center">
              <p className="text-xs font-semibold text-zinc-300">Выберите марку:</p>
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
    <section id="catalog-quick-select" className="space-y-1.5">
      {!selectedBrand && (
        <div className="flex items-center justify-between">
          <h2 className="text-[11px] font-bold tracking-[0.14em] text-zinc-400 uppercase">
            Быстрый выбор
          </h2>
        </div>
      )}

      <div className="surface-card rounded-2xl p-3 sm:p-3.5">
        {/* Compact breadcrumb bar when at least a brand is selected */}
        {selectedBrand && (
          <div className="flex flex-wrap items-center justify-between gap-2">
            <div className="flex flex-wrap items-center gap-1.5">
              <button
                type="button"
                onClick={() => onSelectBrand(undefined)}
                className="inline-flex cursor-pointer items-center gap-1.5 rounded-full border border-gold-400/50 bg-ember-500/15 px-3 py-1 text-xs font-semibold text-gold-200 transition-colors hover:border-gold-300 hover:bg-ember-500/25"
                title="Сменить марку"
              >
                <span>{selectedBrand.name}</span>
                <X className="h-3 w-3 opacity-80" />
              </button>

              {selectedModel && (
                <>
                  <ChevronRight className="h-3.5 w-3.5 text-zinc-500" />
                  <button
                    type="button"
                    onClick={() => onSelectModel(undefined)}
                    className="inline-flex cursor-pointer items-center gap-1.5 rounded-full border border-gold-400/50 bg-ember-500/15 px-3 py-1 text-xs font-semibold text-gold-200 transition-colors hover:border-gold-300 hover:bg-ember-500/25"
                    title="Сменить модель"
                  >
                    <span>{selectedModel.name}</span>
                    <X className="h-3 w-3 opacity-80" />
                  </button>
                </>
              )}

              {selectedGeneration && (
                <>
                  <ChevronRight className="h-3.5 w-3.5 text-zinc-500" />
                  <button
                    type="button"
                    onClick={() => onSelectGeneration(undefined)}
                    className="inline-flex cursor-pointer items-center gap-1.5 rounded-full border border-gold-400/50 bg-ember-500/15 px-3 py-1 text-xs font-semibold text-gold-200 transition-colors hover:border-gold-300 hover:bg-ember-500/25"
                    title="Сменить поколение"
                  >
                    <span>{formatGenerationLabel(selectedGeneration)}</span>
                    <X className="h-3 w-3 opacity-80" />
                  </button>
                </>
              )}
            </div>

            <button
              type="button"
              onClick={() => onSelectBrand(undefined)}
              className="inline-flex cursor-pointer items-center gap-1 text-xs font-semibold text-zinc-400 transition-colors hover:text-gold-300"
            >
              <X className="h-3.5 w-3.5" />
              Сбросить выбор
            </button>
          </div>
        )}

        {/* Step 1: Brand — shown only when no brand is selected */}
        <AnimatePresence initial={false}>
          {!selectedBrand && (
            <motion.div
              key="step-brand"
              initial={{ height: 0, opacity: 0 }}
              animate={{ height: 'auto', opacity: 1 }}
              exit={{ height: 0, opacity: 0 }}
              transition={{ duration: 0.22, ease: EXPAND_EASE }}
              className="overflow-hidden"
            >
              <div className="space-y-2">
                <div className="flex min-h-8 flex-wrap items-center justify-between gap-2">
                  <p className="text-xs font-semibold text-zinc-300">Выберите марку:</p>

            <AnimatePresence initial={false}>
              {effectiveShowAllBrands && (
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
                  {!isMobile && (
                    <button
                      type="button"
                      onClick={handleCollapseBrands}
                      className="inline-flex h-8 shrink-0 cursor-pointer items-center gap-1 rounded-lg border border-white/10 bg-obsidian-950/75 px-2.5 text-xs font-semibold text-zinc-300 transition-colors hover:border-ember-500/50 hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ember-500/70"
                    >
                      <ChevronUp className="h-3.5 w-3.5 text-ember-400" />
                      Свернуть
                    </button>
                  )}
                </motion.div>
              )}
            </AnimatePresence>
          </div>

          <div className="relative min-h-[76px]">
            <HorizontalScrollRow className="gap-2 pt-1.5 pb-1.5 sm:grid sm:grid-cols-5 sm:gap-2.5 sm:pt-0.5 sm:pb-0 lg:grid-cols-10">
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

                {!isMobile && hasMoreBrands && !showAllBrands && (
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
                    className="flex h-[64px] w-[78px] shrink-0 cursor-pointer flex-col items-center justify-center gap-1 rounded-xl border border-dashed border-white/15 bg-obsidian-950/40 px-1.5 py-1.5 text-zinc-400 transition-colors hover:border-ember-400/50 hover:bg-obsidian-850/70 hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ember-500/70 sm:h-[74px] sm:w-auto sm:gap-1 sm:px-2 sm:py-2"
                  >
                    <Plus className="h-5 w-5" />
                    <span className="text-[11px] font-semibold">Все марки</span>
                  </motion.button>
                )}
              </AnimatePresence>
            </HorizontalScrollRow>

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
            </motion.div>
          )}
        </AnimatePresence>

        {/* Step 2: Model — shown when brand is selected and model is not yet selected */}
        <AnimatePresence initial={false}>
          {selectedBrand && !selectedModel && (
            <motion.div
              key="step-model"
              initial={{ height: 0, opacity: 0 }}
              animate={{ height: 'auto', opacity: 1 }}
              exit={{ height: 0, opacity: 0 }}
              transition={{ duration: 0.22, ease: EXPAND_EASE }}
              className="overflow-hidden"
            >
              <QuickChipSection
                key={selectedBrand.id}
                title={`Модель ${selectedBrand.name}:`}
                items={modelChipItems}
                selectedId={selectedModelId}
                isPending={modelsQuery.isPending}
                emptyText={`Для марки ${selectedBrand.name} модели пока не добавлены`}
                searchPlaceholder="Поиск модели..."
                clearSearchAriaLabel="Очистить поиск модели"
                expandLabel="Все модели"
                emptySearchText={(query) => `Модель «${query}» не найдена`}
                collapsedLimit={14}
                skeletonCount={6}
                skeletonWidthClass="w-20"
                onSelect={onSelectModel}
              />
            </motion.div>
          )}
        </AnimatePresence>

        {/* Step 3: Generation — shown when model is selected and generation is not yet selected */}
        <AnimatePresence initial={false}>
          {selectedModel && !selectedGeneration && (
            <motion.div
              key="step-generation"
              initial={{ height: 0, opacity: 0 }}
              animate={{ height: 'auto', opacity: 1 }}
              exit={{ height: 0, opacity: 0 }}
              transition={{ duration: 0.22, ease: EXPAND_EASE }}
              className="overflow-hidden"
            >
              <QuickChipSection
                key={selectedModel.id}
                title={`Поколение ${selectedModel.name}:`}
                items={generationChipItems}
                selectedId={selectedGenerationId}
                isPending={generationsQuery.isPending}
                emptyText="Поколения пока не добавлены"
                searchPlaceholder="Поиск поколения..."
                clearSearchAriaLabel="Очистить поиск поколения"
                expandLabel="Все поколения"
                emptySearchText={(query) => `Поколение «${query}» не найдено`}
                collapsedLimit={8}
                skeletonCount={4}
                skeletonWidthClass="w-32"
                onSelect={onSelectGeneration}
              />
            </motion.div>
          )}
        </AnimatePresence>
      </div>
    </section>
  );
}
