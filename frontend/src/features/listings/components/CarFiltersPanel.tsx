import { useEffect, useState } from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { ChevronDown, Search, SlidersHorizontal } from 'lucide-react';
import { cn } from '@/shared/lib/cn';
import { formatNumber } from '@/shared/lib/formatters';
import { Button, Input } from '@/shared/ui';
import { LocationCascadeSelect } from '@/features/catalog/components/LocationCascadeSelect';
import { OptionsFiltersAccordion } from '@/features/listings/components/filters/OptionsFiltersAccordion';
import { PriceYearFiltersSection } from '@/features/listings/components/filters/PriceYearFiltersSection';
import {
  SpecsFiltersSection,
  SpecsQuickChips,
} from '@/features/listings/components/filters/SpecsFiltersSection';
import type { CarSearchCriteria } from '@/features/listings/types/carTypes';

const SEARCH_DEBOUNCE_MS = 350;

export interface CarFiltersPanelProps {
  criteria: CarSearchCriteria;
  onChange: (patch: Partial<CarSearchCriteria>) => void;
  onReset: () => void;
  activeCount: number;
  totalFound?: number;
  isSearching?: boolean;
  onApply?: () => void;
  stickyApply?: boolean;
}

export function CarFiltersPanel({
  criteria,
  onChange,
  onReset,
  activeCount,
  totalFound,
  isSearching = false,
  onApply,
  stickyApply = false,
}: CarFiltersPanelProps) {
  const [searchDraft, setSearchDraft] = useState(criteria.searchText ?? '');
  const [showMore, setShowMore] = useState(false);
  const [resetKey, setResetKey] = useState(0);
  const externalSearchText = criteria.searchText ?? '';

  function handleReset() {
    setSearchDraft('');
    setResetKey((prev) => prev + 1);
    onReset();
  }

  useEffect(() => {
    setSearchDraft(externalSearchText);
  }, [externalSearchText]);

  useEffect(() => {
    const trimmed = searchDraft.trim();
    if (trimmed === externalSearchText) return;

    const timer = window.setTimeout(() => {
      onChange({ searchText: trimmed || undefined });
    }, SEARCH_DEBOUNCE_MS);

    return () => window.clearTimeout(timer);
  }, [searchDraft, externalSearchText, onChange]);

  const extendedActiveCount = [
    criteria.searchText,
    criteria.engineType,
    criteria.driveTrain,
    criteria.minEngineVolume,
    criteria.maxEngineVolume,
    criteria.carState,
    criteria.color,
    criteria.regionId,
    criteria.cityId,
  ].filter((v) => v !== undefined && v !== '').length;

  return (
    <div className="space-y-4">
      <div className="flex items-center justify-between border-b border-white/8 pb-3">
        <div className="flex items-center gap-2">
          <SlidersHorizontal className="h-4 w-4 text-ember-500" />
          <h2 className="text-sm font-bold text-white">Фильтры</h2>
          {activeCount > 0 && (
            <span className="rounded-full bg-ember-500/20 px-1.5 py-0.5 text-[11px] font-bold text-ember-300">
              {activeCount}
            </span>
          )}
        </div>
        <button
          type="button"
          onMouseDown={(e) => e.preventDefault()}
          onClick={handleReset}
          disabled={activeCount === 0}
          className="cursor-pointer text-xs font-semibold text-gold-300 transition-colors hover:text-gold-200 disabled:cursor-default disabled:text-zinc-500 disabled:opacity-70"
        >
          Сбросить
        </button>
      </div>

      <PriceYearFiltersSection key={`price-${resetKey}`} criteria={criteria} onChange={onChange} />

      <div className="border-t border-white/8 pt-4">
        <SpecsQuickChips criteria={criteria} onChange={onChange} />
      </div>

      {/* Collapsible extended filters to keep sidebar crisp like the reference */}
      <div className="border-t border-white/8 pt-3">
        <button
          type="button"
          onClick={() => setShowMore((prev) => !prev)}
          aria-expanded={showMore}
          className="flex w-full cursor-pointer items-center justify-between py-1 text-xs font-semibold text-zinc-300 transition-colors hover:text-white"
        >
          <span className="flex items-center gap-1.5">
            <span>Ещё параметры и локация</span>
            {extendedActiveCount > 0 && (
              <span className="rounded-full bg-gold-400/20 px-1.5 py-0.5 text-[10px] font-bold text-gold-300">
                {extendedActiveCount}
              </span>
            )}
          </span>
          <ChevronDown
            className={cn(
              'h-4 w-4 text-zinc-500 transition-transform duration-200',
              showMore && 'rotate-180 text-ember-400',
            )}
          />
        </button>

        <AnimatePresence initial={false}>
          {showMore && (
            <motion.div
              key="extended-filters"
              initial={{ opacity: 0, height: 0 }}
              animate={{ opacity: 1, height: 'auto' }}
              exit={{ opacity: 0, height: 0 }}
              transition={{ duration: 0.2 }}
              className="overflow-hidden"
            >
              <div className="space-y-4 pt-3">
                <Input
                  placeholder="Поиск по описанию, цвету..."
                  leftIcon={<Search className="h-3.5 w-3.5" />}
                  value={searchDraft}
                  onChange={(e) => setSearchDraft(e.target.value)}
                  onKeyDown={(e) => {
                    if (e.key === 'Enter') {
                      onChange({ searchText: searchDraft.trim() || undefined });
                    }
                  }}
                  className="h-9 rounded-lg text-xs"
                />

                <SpecsFiltersSection key={`specs-${resetKey}`} criteria={criteria} onChange={onChange} />

                <div className="space-y-2.5 border-t border-white/8 pt-3">
                  <p className="text-xs font-semibold text-zinc-300">Локация</p>
                  <LocationCascadeSelect
                    regionId={criteria.regionId ?? ''}
                    cityId={criteria.cityId ?? ''}
                    onRegionChange={(regionId) =>
                      onChange({
                        regionId: regionId || undefined,
                        cityId: undefined,
                      })
                    }
                    onCityChange={(cityId) => onChange({ cityId: cityId || undefined })}
                  />
                </div>

                <OptionsFiltersAccordion criteria={criteria} onChange={onChange} />
              </div>
            </motion.div>
          )}
        </AnimatePresence>
      </div>

      {totalFound !== undefined && (
        <div
          className={cn(
            stickyApply
              ? 'sticky bottom-0 z-10 -mx-5 -mb-5 border-t border-white/8 bg-obsidian-900/95 px-5 py-3 backdrop-blur-md'
              : 'pt-1',
          )}
        >
          <Button type="button" size="md" className="w-full" onClick={onApply}>
            {isSearching
              ? 'Обновляем список…'
              : `Показать результаты · ${formatNumber(totalFound)} авто`}
          </Button>
        </div>
      )}
    </div>
  );
}
