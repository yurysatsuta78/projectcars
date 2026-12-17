import type { FieldErrors, Path, UseFormRegisterReturn } from 'react-hook-form';
import {
  BODY_TYPES,
  CAR_COLORS,
  CAR_OPTION_GROUPS,
  CAR_STATES,
  DRIVE_TRAINS,
  ENGINE_TYPES,
  INTERIOR_COLORS,
  INTERIOR_MATERIALS,
  MAX_CAR_YEAR,
  MIN_CAR_YEAR,
  REGISTRATION_COUNTRIES,
  TRANSMISSION_TYPES,
} from '@/shared/config/carConstants';
import { formatCurrencyValue } from '@/shared/config/currency';
import { Card, Checkbox, Input, Select, Textarea } from '@/shared/ui';
import type { EditCarFormValues } from '@/features/listings/types/carFormSchema';

export type BaseCarFieldPath = Path<EditCarFormValues>;

export interface CarFormFieldsProps {
  registerField: (name: BaseCarFieldPath) => UseFormRegisterReturn;
  errors: FieldErrors<EditCarFormValues>;
  priceValue: number;
  descriptionLength: number;
  yearHint?: string;
}

export function CarFormFields({
  registerField,
  errors,
  priceValue,
  descriptionLength,
  yearHint,
}: CarFormFieldsProps) {
  return (
    <div className="space-y-6">
      <Card className="space-y-5 p-6">
        <h2 className="text-base font-bold text-gold-300">Цена и основные характеристики</h2>

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
          <div>
            <Input
              label="Цена (базовая, USD) *"
              type="number"
              step="1"
              min={1}
              placeholder="18500"
              rightSlot="$"
              error={errors.price?.message}
              {...registerField('price')}
            />
            {priceValue > 0 && (
              <p className="mt-1.5 font-mono text-xs text-zinc-400">
                ≈ {formatCurrencyValue(priceValue, 'BYN')} · {formatCurrencyValue(priceValue, 'RUB')}
              </p>
            )}
          </div>

          <Input
            label="Год выпуска *"
            type="number"
            min={MIN_CAR_YEAR}
            max={MAX_CAR_YEAR}
            placeholder="2020"
            hint={yearHint}
            error={errors.prodYear?.message}
            {...registerField('prodYear')}
          />

          <Input
            label="Пробег, км *"
            type="number"
            min={0}
            placeholder="85000"
            rightSlot="км"
            error={errors.mileage?.message}
            {...registerField('mileage')}
          />

          <Select
            label="Тип двигателя *"
            placeholder="Выберите двигатель"
            options={ENGINE_TYPES.map((v) => ({ value: v, label: v }))}
            error={errors.engineType?.message}
            {...registerField('engineType')}
          />

          <Input
            label="Объём двигателя, л *"
            type="number"
            step="0.1"
            min={0}
            max={29.9}
            placeholder="2.0"
            hint="Для электромобилей укажите 0"
            rightSlot="л"
            error={errors.engineVolume?.message}
            {...registerField('engineVolume')}
          />

          <Input
            label="Мощность, л.с. *"
            type="number"
            min={1}
            max={5000}
            placeholder="190"
            rightSlot="л.с."
            error={errors.enginePower?.message}
            {...registerField('enginePower')}
          />

          <Select
            label="Коробка передач *"
            placeholder="Выберите КПП"
            options={TRANSMISSION_TYPES.map((v) => ({ value: v, label: v }))}
            error={errors.transmissionType?.message}
            {...registerField('transmissionType')}
          />

          <Select
            label="Привод *"
            placeholder="Выберите привод"
            options={DRIVE_TRAINS.map((v) => ({ value: v, label: v }))}
            error={errors.driveTrain?.message}
            {...registerField('driveTrain')}
          />

          <Select
            label="Тип кузова *"
            placeholder="Выберите кузов"
            options={BODY_TYPES.map((v) => ({ value: v, label: v }))}
            error={errors.bodyType?.message}
            {...registerField('bodyType')}
          />
        </div>
      </Card>

      <Card className="space-y-5 p-6">
        <h2 className="text-base font-bold text-gold-300">Внешний вид, салон и состояние</h2>
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
          <Select
            label="Цвет кузова *"
            placeholder="Выберите цвет"
            options={CAR_COLORS.map((v) => ({ value: v, label: v }))}
            error={errors.color?.message}
            {...registerField('color')}
          />

          <Select
            label="Цвет салона *"
            placeholder="Выберите цвет салона"
            options={INTERIOR_COLORS.map((v) => ({ value: v, label: v }))}
            error={errors.interiorColor?.message}
            {...registerField('interiorColor')}
          />

          <Select
            label="Материал салона *"
            placeholder="Выберите материал"
            options={INTERIOR_MATERIALS.map((v) => ({ value: v, label: v }))}
            error={errors.interiorMaterial?.message}
            {...registerField('interiorMaterial')}
          />

          <Select
            label="Состояние *"
            placeholder="Выберите состояние"
            options={CAR_STATES.map((v) => ({ value: v, label: v }))}
            error={errors.carState?.message}
            {...registerField('carState')}
          />

          <Select
            label="Страна регистрации *"
            placeholder="Выберите страну"
            options={REGISTRATION_COUNTRIES.map((v) => ({ value: v, label: v }))}
            error={errors.registrationCountry?.message}
            {...registerField('registrationCountry')}
          />
        </div>

        <Textarea
          label="Описание *"
          placeholder="Расскажите об истории обслуживания, особенностях комплектации, наличии второго комплекта резины..."
          rows={5}
          maxLength={2000}
          hint={`${descriptionLength} / 2000 символов`}
          error={errors.description?.message}
          {...registerField('description')}
        />
      </Card>

      <Card className="space-y-5 p-6">
        <h2 className="text-base font-bold text-gold-300">Комплектация и опции</h2>
        <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-3">
          {CAR_OPTION_GROUPS.map((group) => (
            <div key={group.title} className="space-y-2.5">
              <p className="text-xs font-bold tracking-wider text-zinc-400 uppercase">
                {group.title}
              </p>
              <div className="space-y-2">
                {group.items.map((item) => (
                  <Checkbox
                    key={item.key}
                    label={item.label}
                    {...registerField(`options.${item.key}`)}
                  />
                ))}
              </div>
            </div>
          ))}
        </div>
      </Card>
    </div>
  );
}
