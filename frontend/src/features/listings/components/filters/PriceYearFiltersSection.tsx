import { useCallback } from 'react';
import { MAX_CAR_YEAR, MIN_CAR_YEAR } from '@/shared/config/carConstants';
import { useCurrency } from '@/shared/config/currency';
import { DebouncedNumberInput } from '@/features/listings/components/filters/DebouncedNumberInput';
import { PriceRangeSlider } from '@/features/listings/components/filters/PriceRangeSlider';
import type { CarSearchCriteria } from '@/features/listings/types/carTypes';

export interface PriceYearFiltersSectionProps {
  criteria: CarSearchCriteria;
  onChange: (patch: Partial<CarSearchCriteria>) => void;
}

export function PriceYearFiltersSection({
  criteria,
  onChange,
}: PriceYearFiltersSectionProps) {
  const { symbol, fromUsd, toUsd } = useCurrency();

  const minPriceDisplay =
    criteria.minPrice !== undefined ? fromUsd(criteria.minPrice) : undefined;
  const maxPriceDisplay =
    criteria.maxPrice !== undefined ? fromUsd(criteria.maxPrice) : undefined;

  const commitMinPrice = useCallback(
    (val: number | undefined) => onChange({ minPrice: val !== undefined ? toUsd(val) : undefined }),
    [onChange, toUsd],
  );

  const commitMaxPrice = useCallback(
    (val: number | undefined) => onChange({ maxPrice: val !== undefined ? toUsd(val) : undefined }),
    [onChange, toUsd],
  );

  const commitPriceRange = useCallback(
    (minUsd: number | undefined, maxUsd: number | undefined) => {
      onChange({ minPrice: minUsd, maxPrice: maxUsd });
    },
    [onChange],
  );

  const commitMinYear = useCallback(
    (val: number | undefined) => onChange({ minYear: val }),
    [onChange],
  );

  const commitMaxYear = useCallback(
    (val: number | undefined) => onChange({ maxYear: val }),
    [onChange],
  );

  const commitMinMileage = useCallback(
    (val: number | undefined) => onChange({ minMileage: val }),
    [onChange],
  );

  const commitMaxMileage = useCallback(
    (val: number | undefined) => onChange({ maxMileage: val }),
    [onChange],
  );

  return (
    <div className="space-y-4">
      <div className="space-y-2">
        <p className="text-xs font-semibold text-zinc-300">Цена, {symbol}</p>
        <div className="grid grid-cols-2 gap-2">
          <DebouncedNumberInput
            min={0}
            placeholder="от"
            value={minPriceDisplay}
            onCommit={commitMinPrice}
            className="h-9 rounded-lg px-3 text-xs"
          />
          <DebouncedNumberInput
            min={0}
            placeholder="до"
            value={maxPriceDisplay}
            onCommit={commitMaxPrice}
            className="h-9 rounded-lg px-3 text-xs"
          />
        </div>
        <PriceRangeSlider
          minPriceUsd={criteria.minPrice}
          maxPriceUsd={criteria.maxPrice}
          onCommitRange={commitPriceRange}
        />
      </div>

      <div className="space-y-1.5">
        <p className="text-xs font-semibold text-zinc-300">Год выпуска</p>
        <div className="grid grid-cols-2 gap-2">
          <DebouncedNumberInput
            min={MIN_CAR_YEAR}
            max={MAX_CAR_YEAR}
            placeholder="от"
            value={criteria.minYear}
            onCommit={commitMinYear}
            className="h-9 rounded-lg px-2.5 text-xs"
          />
          <DebouncedNumberInput
            min={MIN_CAR_YEAR}
            max={MAX_CAR_YEAR}
            placeholder="до"
            value={criteria.maxYear}
            onCommit={commitMaxYear}
            className="h-9 rounded-lg px-2.5 text-xs"
          />
        </div>
      </div>

      <div className="space-y-1.5">
        <p className="text-xs font-semibold text-zinc-300">Пробег, км</p>
        <div className="grid grid-cols-2 gap-2">
          <DebouncedNumberInput
            min={0}
            placeholder="от"
            value={criteria.minMileage}
            onCommit={commitMinMileage}
            className="h-9 rounded-lg px-2.5 text-xs"
          />
          <DebouncedNumberInput
            min={0}
            placeholder="до"
            value={criteria.maxMileage}
            onCommit={commitMaxMileage}
            className="h-9 rounded-lg px-2.5 text-xs"
          />
        </div>
      </div>
    </div>
  );
}
