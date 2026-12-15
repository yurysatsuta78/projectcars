import { useEffect, useState } from 'react';
import { RotateCcw, Search, SlidersHorizontal } from 'lucide-react';
import { Button, Input } from '@/shared/ui';
import { LocationCascadeSelect } from '@/features/catalog/components/LocationCascadeSelect';
import { VehicleCascadeSelect } from '@/features/catalog/components/VehicleCascadeSelect';
import { OptionsFiltersAccordion } from '@/features/listings/components/filters/OptionsFiltersAccordion';
import { PriceYearFiltersSection } from '@/features/listings/components/filters/PriceYearFiltersSection';
import { SpecsFiltersSection } from '@/features/listings/components/filters/SpecsFiltersSection';
import type { CarSearchCriteria } from '@/features/listings/types/carTypes';

const SEARCH_DEBOUNCE_MS = 350;

export interface CarFiltersPanelProps {
  criteria: CarSearchCriteria;
  onChange: (patch: Partial<CarSearchCriteria>) => void;
  onReset: () => void;
  activeCount: number;
}

export function CarFiltersPanel({
  criteria,
  onChange,
  onReset,
  activeCount,
}: CarFiltersPanelProps) {
  const [searchDraft, setSearchDraft] = useState(criteria.searchText ?? '');
  const externalSearchText = criteria.searchText ?? '';

  // Keep draft synced when URL filters are reset externally
  useEffect(() => {
    setSearchDraft(externalSearchText);
  }, [externalSearchText]);

  // Debounce text search updates so typing does not spam POST /cars/search
  useEffect(() => {
    const trimmed = searchDraft.trim();
    if (trimmed === externalSearchText) return;

    const timer = window.setTimeout(() => {
      onChange({ searchText: trimmed || undefined });
    }, SEARCH_DEBOUNCE_MS);

    return () => window.clearTimeout(timer);
  }, [searchDraft, externalSearchText, onChange]);

  return (
    <div className="space-y-5">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-2">
          <SlidersHorizontal className="h-4 w-4 text-ember-400" />
          <h2 className="text-sm font-bold text-white">Фильтры</h2>
          {activeCount > 0 && (
            <span className="rounded-full bg-ember-500/20 px-2 py-0.5 text-xs font-bold text-gold-300">
              {activeCount}
            </span>
          )}
        </div>
        {activeCount > 0 && (
          <Button
            type="button"
            variant="ghost"
            size="sm"
            onClick={onReset}
            leftIcon={<RotateCcw className="h-3.5 w-3.5" />}
            className="h-8 px-2 text-xs text-ember-400 hover:text-gold-300"
          >
            Сбросить
          </Button>
        )}
      </div>

      <Input
        placeholder="Поиск по описанию, цвету..."
        leftIcon={<Search className="h-4 w-4" />}
        value={searchDraft}
        onChange={(e) => setSearchDraft(e.target.value)}
        onKeyDown={(e) => {
          if (e.key === 'Enter') {
            onChange({ searchText: searchDraft.trim() || undefined });
          }
        }}
      />

      <div className="space-y-3 border-t border-white/8 pt-4">
        <p className="text-xs font-bold tracking-wider text-gold-400/90 uppercase">Автомобиль</p>
        <VehicleCascadeSelect
          brandId={criteria.brandId ?? ''}
          modelId={criteria.modelId ?? ''}
          generationId={criteria.generationId ?? ''}
          onBrandChange={(brandId) =>
            onChange({
              brandId: brandId || undefined,
              modelId: undefined,
              generationId: undefined,
            })
          }
          onModelChange={(modelId) =>
            onChange({
              modelId: modelId || undefined,
              generationId: undefined,
            })
          }
          onGenerationChange={(generationId) =>
            onChange({ generationId: generationId || undefined })
          }
        />
      </div>

      <PriceYearFiltersSection criteria={criteria} onChange={onChange} />
      <SpecsFiltersSection criteria={criteria} onChange={onChange} />

      <div className="space-y-3 border-t border-white/8 pt-4">
        <p className="text-xs font-bold tracking-wider text-gold-400/90 uppercase">Локация</p>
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
  );
}
