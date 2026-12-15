import { Check } from 'lucide-react';
import { CAR_OPTION_GROUPS } from '@/shared/config/carConstants';
import {
  formatEnginePower,
  formatEngineVolume,
  formatMileage,
} from '@/shared/lib/formatters';
import { Card } from '@/shared/ui';
import type { Car } from '@/features/listings/types/carTypes';

export interface CarSpecsCardProps {
  car: Car;
}

export function CarSpecsCard({ car }: CarSpecsCardProps) {
  const specs = [
    { label: 'Год выпуска', value: `${car.prodYear}` },
    { label: 'Пробег', value: formatMileage(car.mileage) },
    {
      label: 'Двигатель',
      value: `${formatEngineVolume(car.engineVolume, car.engineType)}, ${car.engineType}`,
    },
    { label: 'Мощность', value: formatEnginePower(car.enginePower) },
    { label: 'Коробка передач', value: car.transmissionType },
    { label: 'Привод', value: car.driveTrain },
    { label: 'Тип кузова', value: car.bodyType },
    { label: 'Цвет кузова', value: car.color },
    { label: 'Салон', value: `${car.interiorMaterial}, ${car.interiorColor}` },
    { label: 'Состояние', value: car.carState },
    { label: 'Регистрация', value: car.registrationCountry },
    {
      label: 'Локация',
      value: [car.cityName, car.regionName].filter(Boolean).join(', ') || 'Не указана',
    },
  ];

  const activeOptionGroups = CAR_OPTION_GROUPS.map((group) => ({
    title: group.title,
    items: group.items.filter((item) => car.options[item.key]),
  })).filter((group) => group.items.length > 0);

  return (
    <div className="space-y-6">
      <Card className="p-6">
        <h2 className="mb-4 text-lg font-bold text-white">Характеристики</h2>
        <dl className="grid grid-cols-1 gap-x-8 gap-y-3 sm:grid-cols-2">
          {specs.map((spec) => (
            <div
              key={spec.label}
              className="flex items-baseline justify-between gap-4 border-b border-white/8 pb-2.5 text-sm"
            >
              <dt className="text-zinc-400">{spec.label}</dt>
              <dd className="text-right font-semibold text-white">{spec.value}</dd>
            </div>
          ))}
        </dl>
      </Card>

      <Card className="p-6">
        <h2 className="mb-3 text-lg font-bold text-white">Комментарий продавца</h2>
        <p className="whitespace-pre-line text-sm leading-relaxed text-zinc-300">
          {car.description}
        </p>
      </Card>

      {activeOptionGroups.length > 0 && (
        <Card className="p-6">
          <h2 className="mb-4 text-lg font-bold text-white">Комплектация и опции</h2>
          <div className="grid grid-cols-1 gap-5 sm:grid-cols-2">
            {activeOptionGroups.map((group) => (
              <div key={group.title} className="space-y-2.5">
                <h3 className="text-xs font-bold tracking-wider text-gold-400 uppercase">
                  {group.title}
                </h3>
                <ul className="space-y-1.5">
                  {group.items.map((item) => (
                    <li key={item.key} className="flex items-center gap-2 text-sm text-zinc-200">
                      <Check className="h-4 w-4 shrink-0 text-ember-400" />
                      {item.label}
                    </li>
                  ))}
                </ul>
              </div>
            ))}
          </div>
        </Card>
      )}
    </div>
  );
}
