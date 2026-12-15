import { useCallback } from 'react';
import {
  BODY_TYPES,
  CAR_COLORS,
  CAR_STATES,
  DRIVE_TRAINS,
  ENGINE_TYPES,
  TRANSMISSION_TYPES,
} from '@/shared/config/carConstants';
import { Select } from '@/shared/ui';
import { DebouncedNumberInput } from '@/features/listings/components/filters/DebouncedNumberInput';
import type { CarSearchCriteria } from '@/features/listings/types/carTypes';

export interface SpecsFiltersSectionProps {
  criteria: CarSearchCriteria;
  onChange: (patch: Partial<CarSearchCriteria>) => void;
}

export function SpecsFiltersSection({ criteria, onChange }: SpecsFiltersSectionProps) {
  const commitMinVolume = useCallback(
    (val: number | undefined) => onChange({ minEngineVolume: val }),
    [onChange],
  );

  const commitMaxVolume = useCallback(
    (val: number | undefined) => onChange({ maxEngineVolume: val }),
    [onChange],
  );

  return (
    <div className="space-y-3 border-t border-white/8 pt-4">
      <p className="text-xs font-bold tracking-wider text-gold-400/90 uppercase">Характеристики</p>
      <Select
        label="Коробка передач"
        placeholder="Любая"
        value={criteria.transmissionType ?? ''}
        onChange={(e) => onChange({ transmissionType: e.target.value || undefined })}
        options={TRANSMISSION_TYPES.map((t) => ({ value: t, label: t }))}
      />
      <Select
        label="Тип двигателя"
        placeholder="Любой"
        value={criteria.engineType ?? ''}
        onChange={(e) => onChange({ engineType: e.target.value || undefined })}
        options={ENGINE_TYPES.map((t) => ({ value: t, label: t }))}
      />
      <Select
        label="Тип кузова"
        placeholder="Любой"
        value={criteria.bodyType ?? ''}
        onChange={(e) => onChange({ bodyType: e.target.value || undefined })}
        options={BODY_TYPES.map((t) => ({ value: t, label: t }))}
      />
      <Select
        label="Привод"
        placeholder="Любой"
        value={criteria.driveTrain ?? ''}
        onChange={(e) => onChange({ driveTrain: e.target.value || undefined })}
        options={DRIVE_TRAINS.map((t) => ({ value: t, label: t }))}
      />
      <div className="grid grid-cols-2 gap-2.5">
        <DebouncedNumberInput
          step="0.1"
          min={0}
          placeholder="Объём от, л"
          value={criteria.minEngineVolume}
          onCommit={commitMinVolume}
        />
        <DebouncedNumberInput
          step="0.1"
          min={0}
          placeholder="Объём до, л"
          value={criteria.maxEngineVolume}
          onCommit={commitMaxVolume}
        />
      </div>
      <div className="grid grid-cols-2 gap-2.5">
        <Select
          label="Состояние"
          placeholder="Любое"
          value={criteria.carState ?? ''}
          onChange={(e) => onChange({ carState: e.target.value || undefined })}
          options={CAR_STATES.map((s) => ({ value: s, label: s }))}
        />
        <Select
          label="Цвет"
          placeholder="Любой"
          value={criteria.color ?? ''}
          onChange={(e) => onChange({ color: e.target.value || undefined })}
          options={CAR_COLORS.map((c) => ({ value: c, label: c }))}
        />
      </div>
    </div>
  );
}
