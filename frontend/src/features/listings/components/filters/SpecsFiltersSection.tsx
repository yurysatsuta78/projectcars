import { useCallback } from 'react';
import { CarFront, Cog } from 'lucide-react';
import {
  BODY_TYPES,
  CAR_COLORS,
  CAR_STATES,
  DRIVE_TRAINS,
  ENGINE_TYPES,
  TRANSMISSION_TYPES,
} from '@/shared/config/carConstants';
import { cn } from '@/shared/lib/cn';
import { Select } from '@/shared/ui';
import { DebouncedNumberInput } from '@/features/listings/components/filters/DebouncedNumberInput';
import type { CarSearchCriteria } from '@/features/listings/types/carTypes';

const QUICK_BODY_CHIPS: ReadonlyArray<{ value: (typeof BODY_TYPES)[number]; label: string }> = [
  { value: 'Седан', label: 'Седан' },
  { value: 'Внедорожник 5 дв.', label: 'Кроссовер' },
  { value: 'Универсал', label: 'Универсал' },
  { value: 'Хэтчбек 5 дв.', label: 'Хэтчбек' },
  { value: 'Купе', label: 'Купе' },
];

const TRANSMISSION_CHIPS: ReadonlyArray<{
  value: (typeof TRANSMISSION_TYPES)[number];
  shortLabel: string;
}> = [
  { value: 'Автомат', shortLabel: 'АКПП' },
  { value: 'Механика', shortLabel: 'МКПП' },
];

export interface SpecsFiltersSectionProps {
  criteria: CarSearchCriteria;
  onChange: (patch: Partial<CarSearchCriteria>) => void;
  showExtendedOnly?: boolean;
}

export function SpecsQuickChips({
  criteria,
  onChange,
}: Pick<SpecsFiltersSectionProps, 'criteria' | 'onChange'>) {
  return (
    <div className="space-y-4">
      <div className="space-y-2">
        <p className="text-xs font-semibold text-zinc-300">Кузов</p>
        <div className="flex flex-wrap gap-1.5">
          {QUICK_BODY_CHIPS.map((item) => {
            const active = criteria.bodyType === item.value;
            return (
              <button
                key={item.value}
                type="button"
                onClick={() => onChange({ bodyType: active ? undefined : item.value })}
                className={cn(
                  'inline-flex cursor-pointer items-center gap-1.5 rounded-lg border px-2.5 py-1.5 text-[11px] font-semibold transition-colors',
                  active
                    ? 'border-ember-500 bg-ember-500/15 text-ember-300'
                    : 'border-white/10 bg-obsidian-950/70 text-zinc-300 hover:border-white/25 hover:text-white',
                )}
              >
                <CarFront className={cn('h-3 w-3', active ? 'text-ember-400' : 'text-zinc-500')} />
                {item.label}
              </button>
            );
          })}
        </div>
      </div>

      <div className="space-y-2">
        <p className="text-xs font-semibold text-zinc-300">Коробка</p>
        <div className="grid grid-cols-2 gap-1.5">
          {TRANSMISSION_CHIPS.map((item) => {
            const active = criteria.transmissionType === item.value;
            return (
              <button
                key={item.value}
                type="button"
                onClick={() => onChange({ transmissionType: active ? undefined : item.value })}
                className={cn(
                  'inline-flex cursor-pointer items-center justify-center gap-1.5 rounded-lg border px-3 py-1.5 text-xs font-semibold transition-colors',
                  active
                    ? 'border-ember-500 bg-ember-500/15 text-ember-300'
                    : 'border-white/10 bg-obsidian-950/70 text-zinc-300 hover:border-white/25 hover:text-white',
                )}
              >
                <Cog className={cn('h-3.5 w-3.5', active ? 'text-ember-400' : 'text-zinc-500')} />
                {item.shortLabel}
              </button>
            );
          })}
        </div>
      </div>
    </div>
  );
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

  const commitMinMileage = useCallback(
    (val: number | undefined) => onChange({ minMileage: val }),
    [onChange],
  );

  return (
    <div className="space-y-3">
      <Select
        label="Тип кузова (все)"
        placeholder="Любой"
        value={criteria.bodyType ?? ''}
        onChange={(e) => onChange({ bodyType: e.target.value || undefined })}
        options={BODY_TYPES.map((t) => ({ value: t, label: t }))}
      />
      <Select
        label="Тип двигателя"
        placeholder="Любой"
        value={criteria.engineType ?? ''}
        onChange={(e) => onChange({ engineType: e.target.value || undefined })}
        options={ENGINE_TYPES.map((t) => ({ value: t, label: t }))}
      />
      <Select
        label="Привод"
        placeholder="Любой"
        value={criteria.driveTrain ?? ''}
        onChange={(e) => onChange({ driveTrain: e.target.value || undefined })}
        options={DRIVE_TRAINS.map((t) => ({ value: t, label: t }))}
      />
      <div className="grid grid-cols-2 gap-2">
        <DebouncedNumberInput
          step="0.1"
          min={0}
          placeholder="Объём от, л"
          value={criteria.minEngineVolume}
          onCommit={commitMinVolume}
          className="h-9 rounded-lg px-2.5 text-xs"
        />
        <DebouncedNumberInput
          step="0.1"
          min={0}
          placeholder="Объём до, л"
          value={criteria.maxEngineVolume}
          onCommit={commitMaxVolume}
          className="h-9 rounded-lg px-2.5 text-xs"
        />
      </div>
      <DebouncedNumberInput
        min={0}
        placeholder="Пробег от, км"
        value={criteria.minMileage}
        onCommit={commitMinMileage}
        className="h-9 rounded-lg px-2.5 text-xs"
      />
      <div className="grid grid-cols-2 gap-2">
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
