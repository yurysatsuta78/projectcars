import { useCallback } from 'react';
import { useCurrency } from '@/shared/config/currency';
import { DebouncedNumberInput } from '@/features/listings/components/filters/DebouncedNumberInput';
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
    <div className="space-y-3 border-t border-white/8 pt-4">
      <p className="text-xs font-bold tracking-wider text-gold-400/90 uppercase">
        Цена ({symbol}) и год
      </p>
      <div className="grid grid-cols-2 gap-2.5">
        <DebouncedNumberInput
          min={0}
          placeholder={`От, ${symbol}`}
          value={minPriceDisplay}
          onCommit={commitMinPrice}
        />
        <DebouncedNumberInput
          min={0}
          placeholder={`До, ${symbol}`}
          value={maxPriceDisplay}
          onCommit={commitMaxPrice}
        />
      </div>
      <div className="grid grid-cols-2 gap-2.5">
        <DebouncedNumberInput
          min={1900}
          max={2030}
          placeholder="Год от"
          value={criteria.minYear}
          onCommit={commitMinYear}
        />
        <DebouncedNumberInput
          min={1900}
          max={2030}
          placeholder="Год до"
          value={criteria.maxYear}
          onCommit={commitMaxYear}
        />
      </div>
      <div className="grid grid-cols-2 gap-2.5">
        <DebouncedNumberInput
          min={0}
          placeholder="Пробег от"
          value={criteria.minMileage}
          onCommit={commitMinMileage}
        />
        <DebouncedNumberInput
          min={0}
          placeholder="Пробег до"
          value={criteria.maxMileage}
          onCommit={commitMaxMileage}
        />
      </div>
    </div>
  );
}
