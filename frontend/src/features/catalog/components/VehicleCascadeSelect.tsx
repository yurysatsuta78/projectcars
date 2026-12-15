import { Select } from '@/shared/ui';
import {
  useBrands,
  useGenerations,
  useModels,
} from '@/features/catalog/hooks/useCatalogQueries';
import type { Generation } from '@/features/catalog/types/catalogTypes';

export interface VehicleCascadeSelectProps {
  brandId: string;
  modelId: string;
  generationId: string;
  onBrandChange: (brandId: string) => void;
  onModelChange: (modelId: string) => void;
  onGenerationChange: (generationId: string, generation?: Generation) => void;
  required?: boolean;
  generationError?: string;
  layout?: 'stack' | 'grid';
}

export function VehicleCascadeSelect({
  brandId,
  modelId,
  generationId,
  onBrandChange,
  onModelChange,
  onGenerationChange,
  required = false,
  generationError,
  layout = 'stack',
}: VehicleCascadeSelectProps) {
  const brandsQuery = useBrands();
  const modelsQuery = useModels(brandId || undefined, Boolean(brandId));
  const generationsQuery = useGenerations(modelId || undefined, Boolean(modelId));

  const suffix = required ? ' *' : '';
  const containerClass =
    layout === 'grid' ? 'grid grid-cols-1 gap-4 sm:grid-cols-3' : 'space-y-3';

  return (
    <div className={containerClass}>
      <Select
        label={`Марка${suffix}`}
        placeholder={required ? 'Выберите марку' : 'Любая марка'}
        value={brandId}
        onChange={(e) => onBrandChange(e.target.value)}
        options={(brandsQuery.data ?? []).map((b) => ({ value: b.id, label: b.name }))}
      />

      <Select
        label={`Модель${suffix}`}
        placeholder={
          brandId
            ? required
              ? 'Выберите модель'
              : 'Любая модель'
            : 'Сначала выберите марку'
        }
        disabled={!brandId}
        value={modelId}
        onChange={(e) => onModelChange(e.target.value)}
        options={(modelsQuery.data ?? []).map((m) => ({ value: m.id, label: m.name }))}
      />

      <Select
        label={`Поколение${suffix}`}
        placeholder={
          modelId
            ? required
              ? 'Выберите поколение'
              : 'Любое поколение'
            : 'Сначала выберите модель'
        }
        disabled={!modelId}
        error={generationError}
        value={generationId}
        onChange={(e) => {
          const nextId = e.target.value;
          const matched = generationsQuery.data?.find((g) => g.id === nextId);
          onGenerationChange(nextId, matched);
        }}
        options={(generationsQuery.data ?? []).map((g) => ({
          value: g.id,
          label: `${g.name}${g.restyling ? ' рест.' : ''} (${g.startYear}–${g.endYear})`,
        }))}
      />
    </div>
  );
}
