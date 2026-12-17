import { useMemo } from 'react';
import { Select } from '@/shared/ui';
import { useCities, useRegions } from '@/features/catalog/hooks/useCatalogQueries';

export interface LocationCascadeSelectProps {
  regionId: string;
  cityId: string;
  onRegionChange: (regionId: string) => void;
  onCityChange: (cityId: string) => void;
  required?: boolean;
  allowAllCitiesWithoutRegion?: boolean;
  cityError?: string;
  layout?: 'stack' | 'grid';
}

export function LocationCascadeSelect({
  regionId,
  cityId,
  onRegionChange,
  onCityChange,
  required = false,
  allowAllCitiesWithoutRegion = false,
  cityError,
  layout = 'stack',
}: LocationCascadeSelectProps) {
  const regionsQuery = useRegions();
  const citiesQuery = useCities(
    regionId || undefined,
    allowAllCitiesWithoutRegion || Boolean(regionId),
  );

  const regionNameById = useMemo(() => {
    const map = new Map<string, string>();
    for (const region of regionsQuery.data ?? []) {
      map.set(region.id, region.name);
    }
    return map;
  }, [regionsQuery.data]);

  const showRegionSuffix = allowAllCitiesWithoutRegion && !regionId;
  const cityDisabled = !allowAllCitiesWithoutRegion && !regionId;
  const suffix = required ? ' *' : '';
  const containerClass =
    layout === 'grid' ? 'grid grid-cols-1 gap-4 sm:grid-cols-2' : 'space-y-3';

  return (
    <div className={containerClass}>
      <Select
        label={`Регион${required && !allowAllCitiesWithoutRegion ? ' *' : ''}`}
        placeholder={
          allowAllCitiesWithoutRegion
            ? 'Все регионы'
            : required
              ? 'Выберите регион'
              : 'Любой регион'
        }
        hint={
          allowAllCitiesWithoutRegion && regionId
            ? 'Выберите «Все регионы», чтобы увидеть города других областей'
            : undefined
        }
        value={regionId}
        onChange={(e) => onRegionChange(e.target.value)}
        options={(regionsQuery.data ?? []).map((r) => ({ value: r.id, label: r.name }))}
      />

      <Select
        label={`Город${suffix}`}
        placeholder={
          cityDisabled
            ? 'Сначала выберите регион'
            : required
              ? 'Выберите город'
              : 'Любой город'
        }
        disabled={cityDisabled}
        error={cityError}
        value={cityId}
        onChange={(e) => onCityChange(e.target.value)}
        options={(citiesQuery.data ?? []).map((c) => {
          const regionName = showRegionSuffix ? regionNameById.get(c.regionId) : undefined;
          return {
            value: c.id,
            label: regionName ? `${c.name} (${regionName})` : c.name,
          };
        })}
      />
    </div>
  );
}
