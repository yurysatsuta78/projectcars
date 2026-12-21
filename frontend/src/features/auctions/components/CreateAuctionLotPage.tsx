import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Gavel, Info, ShieldCheck, Upload } from 'lucide-react';
import {
  BODY_TYPES,
  CAR_COLORS,
  CAR_OPTION_GROUPS,
  CAR_STATES,
  DEFAULT_CAR_OPTIONS,
  DRIVE_TRAINS,
  ENGINE_TYPES,
  INTERIOR_COLORS,
  INTERIOR_MATERIALS,
  MAX_CAR_YEAR,
  MIN_CAR_YEAR,
  REGISTRATION_COUNTRIES,
  TRANSMISSION_TYPES,
  type CarOptionKey,
  type CarOptionsMap,
} from '@/shared/config/carConstants';
import { ApiError } from '@/shared/api/errors';
import { Button, Card, Checkbox, Input, Select, Textarea, useToast } from '@/shared/ui';
import { VehicleCascadeSelect } from '@/features/catalog/components/VehicleCascadeSelect';
import { LocationCascadeSelect } from '@/features/catalog/components/LocationCascadeSelect';
import { ImageDropzone } from '@/features/listings/components/ImageDropzone';
import { useCreateAuctionLot } from '@/features/auctions/hooks/useAuctionQueries';
import { useCreateCheckoutSession } from '@/features/billing/hooks/useBillingQueries';

const VIN_REGEX = /^[A-HJ-NPR-Z0-9]{17}$/;

const DURATION_OPTIONS = [
  { value: '24', label: '24 часа (1 день)' },
  { value: '72', label: '72 часа (3 дня)' },
  { value: '120', label: '120 часов (5 дней)' },
  { value: '168', label: '168 часов (7 дней)' },
];

export function CreateAuctionLotPage() {
  const navigate = useNavigate();
  const toast = useToast();
  const createMutation = useCreateAuctionLot();
  const createSessionMutation = useCreateCheckoutSession();

  const [brandId, setBrandId] = useState('');
  const [modelId, setModelId] = useState('');
  const [generationId, setGenerationId] = useState('');
  const [regionId, setRegionId] = useState('');
  const [cityId, setCityId] = useState('');

  const [prodYear, setProdYear] = useState('2020');
  const [mileage, setMileage] = useState('50000');
  const [engineVolume, setEngineVolume] = useState('2.0');
  const [enginePower, setEnginePower] = useState('200');
  const [engineType, setEngineType] = useState<string>(ENGINE_TYPES[0]);
  const [transmissionType, setTransmissionType] = useState<string>(TRANSMISSION_TYPES[0]);
  const [driveTrain, setDriveTrain] = useState<string>(DRIVE_TRAINS[0]);
  const [bodyType, setBodyType] = useState<string>(BODY_TYPES[0]);
  const [color, setColor] = useState<string>(CAR_COLORS[0]);
  const [interiorColor, setInteriorColor] = useState<string>(INTERIOR_COLORS[0]);
  const [interiorMaterial, setInteriorMaterial] = useState<string>(INTERIOR_MATERIALS[0]);
  const [carState, setCarState] = useState<string>(CAR_STATES[0]);
  const [registrationCountry, setRegistrationCountry] = useState<string>(REGISTRATION_COUNTRIES[0]);
  const [description, setDescription] = useState('');
  const [options, setOptions] = useState<CarOptionsMap>({ ...DEFAULT_CAR_OPTIONS });

  function toggleOption(key: CarOptionKey, checked: boolean) {
    setOptions((prev) => ({ ...prev, [key]: checked }));
  }

  const [vin, setVin] = useState('');
  const [vinPlateImage, setVinPlateImage] = useState<File | null>(null);
  const [images, setImages] = useState<File[]>([]);

  const [startPrice, setStartPrice] = useState('10000');
  const [bidStep, setBidStep] = useState('500');
  const [reservePrice, setReservePrice] = useState('');
  const [durationHours, setDurationHours] = useState('72');
  const [requestedStartLocal, setRequestedStartLocal] = useState('');

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();

    if (!generationId) {
      toast.error('Выберите марку, модель и поколение автомобиля');
      return;
    }
    if (!cityId) {
      toast.error('Выберите город');
      return;
    }
    if (images.length === 0) {
      toast.error('Загрузите хотя бы одно фото автомобиля');
      return;
    }

    const normalizedVin = vin.trim().toUpperCase();
    if (normalizedVin && !VIN_REGEX.test(normalizedVin)) {
      toast.error('Неверный формат VIN', 'VIN должен состоять из 17 латинских символов и цифр (без I, O, Q).');
      return;
    }

    const formData = new FormData();
    formData.append('generationId', generationId);
    formData.append('cityId', cityId);
    formData.append('prodYear', prodYear);
    formData.append('mileage', mileage);
    formData.append('engineVolume', engineVolume);
    formData.append('enginePower', enginePower);
    formData.append('engineType', engineType);
    formData.append('transmissionType', transmissionType);
    formData.append('driveTrain', driveTrain);
    formData.append('bodyType', bodyType);
    formData.append('color', color);
    formData.append('interiorColor', interiorColor);
    formData.append('interiorMaterial', interiorMaterial);
    formData.append('carState', carState);
    formData.append('registrationCountry', registrationCountry);
    formData.append('description', description.trim());
    formData.append('options', JSON.stringify(options));
    if (normalizedVin) formData.append('vin', normalizedVin);
    formData.append('startPrice', startPrice);
    formData.append('bidStep', bidStep);
    if (reservePrice.trim()) formData.append('reservePrice', reservePrice.trim());
    formData.append('durationHours', durationHours);
    if (requestedStartLocal) {
      formData.append('requestedStartsAtUtc', new Date(requestedStartLocal).toISOString());
    }

    for (const file of images) {
      formData.append('images', file);
    }
    if (vinPlateImage) {
      formData.append('vinPlateImage', vinPlateImage);
    }

    try {
      const lotId = await createMutation.mutateAsync(formData);
      const session = await createSessionMutation.mutateAsync({ lotId, role: 2 });
      if (session.alreadyAuthorized) {
        toast.success('Заявка отправлена на модерацию!');
        navigate(`/auctions/${lotId}`);
      } else {
        toast.info('Переходим в платёжный шлюз для заморозки задатка $50');
        navigate(`${session.checkoutUrl}?returnTo=${encodeURIComponent(`/auctions/${lotId}`)}`);
      }
    } catch (err) {
      toast.error('Не удалось создать заявку', err instanceof ApiError ? err.message : undefined);
    }
  }

  return (
    <form onSubmit={(e) => void handleSubmit(e)} className="mx-auto max-w-4xl space-y-6">
      <div className="space-y-1">
        <h1 className="text-2xl font-extrabold text-white sm:text-3xl">
          Выставить автомобиль на аукцион
        </h1>
        <p className="text-sm text-zinc-400">
          Заявка проходит премодерацию. После отправки откроется окно платёжного шлюза для временного холда задатка $50 на банковской карте.
        </p>
      </div>

      <Card className="flex items-start gap-3 border-gold-400/25 bg-gold-400/5 p-4 text-sm text-zinc-200">
        <Info className="mt-0.5 h-5 w-5 shrink-0 text-gold-400" />
        <p>
          При подаче заявки на карте временно блокируется задаток <strong>$50</strong>. Если модератор отклонит заявку или торги пройдут без нарушений — сумма автоматически вернётся обратно на карту.
        </p>
      </Card>

      <Card className="space-y-4 p-6">
        <h2 className="text-lg font-bold text-white">1. Автомобиль и локация</h2>
        <VehicleCascadeSelect
          layout="grid"
          required
          brandId={brandId}
          modelId={modelId}
          generationId={generationId}
          onBrandChange={(id) => {
            setBrandId(id);
            setModelId('');
            setGenerationId('');
          }}
          onModelChange={(id) => {
            setModelId(id);
            setGenerationId('');
          }}
          onGenerationChange={(id) => setGenerationId(id)}
        />
        <LocationCascadeSelect
          layout="grid"
          required
          regionId={regionId}
          cityId={cityId}
          onRegionChange={(id) => {
            setRegionId(id);
            setCityId('');
          }}
          onCityChange={setCityId}
        />
      </Card>

      <Card className="space-y-4 p-6">
        <h2 className="text-lg font-bold text-white">2. Характеристики</h2>
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <Input label="Год выпуска *" type="number" min={MIN_CAR_YEAR} max={MAX_CAR_YEAR} value={prodYear} onChange={(e) => setProdYear(e.target.value)} required />
          <Input label="Пробег (км) *" type="number" min={0} value={mileage} onChange={(e) => setMileage(e.target.value)} required />
          <Input label="Объём (л) *" type="number" step="0.1" min={0} max={20} value={engineVolume} onChange={(e) => setEngineVolume(e.target.value)} required />
          <Input label="Мощность (л.с.) *" type="number" min={1} max={3000} value={enginePower} onChange={(e) => setEnginePower(e.target.value)} required />
        </div>

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
          <Select label="Двигатель" value={engineType} onChange={(e) => setEngineType(e.target.value)} options={ENGINE_TYPES.map((v) => ({ value: v, label: v }))} />
          <Select label="Коробка передач" value={transmissionType} onChange={(e) => setTransmissionType(e.target.value)} options={TRANSMISSION_TYPES.map((v) => ({ value: v, label: v }))} />
          <Select label="Привод" value={driveTrain} onChange={(e) => setDriveTrain(e.target.value)} options={DRIVE_TRAINS.map((v) => ({ value: v, label: v }))} />
          <Select label="Кузов" value={bodyType} onChange={(e) => setBodyType(e.target.value)} options={BODY_TYPES.map((v) => ({ value: v, label: v }))} />
          <Select label="Цвет кузова" value={color} onChange={(e) => setColor(e.target.value)} options={CAR_COLORS.map((v) => ({ value: v, label: v }))} />
          <Select label="Состояние" value={carState} onChange={(e) => setCarState(e.target.value)} options={CAR_STATES.map((v) => ({ value: v, label: v }))} />
          <Select label="Цвет салона" value={interiorColor} onChange={(e) => setInteriorColor(e.target.value)} options={INTERIOR_COLORS.map((v) => ({ value: v, label: v }))} />
          <Select label="Материал салона" value={interiorMaterial} onChange={(e) => setInteriorMaterial(e.target.value)} options={INTERIOR_MATERIALS.map((v) => ({ value: v, label: v }))} />
          <Select label="Учёт" value={registrationCountry} onChange={(e) => setRegistrationCountry(e.target.value)} options={REGISTRATION_COUNTRIES.map((v) => ({ value: v, label: v }))} />
        </div>

        <Textarea
          label="Подробное описание состояния *"
          rows={4}
          placeholder="Опишите историю обслуживания, окрасы, комплектацию и нюансы..."
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          required
        />
      </Card>

      <Card className="space-y-4 p-6">
        <h2 className="text-lg font-bold text-white">Комплектация и опции</h2>
        <div className="grid grid-cols-1 gap-6 sm:grid-cols-2">
          {CAR_OPTION_GROUPS.map((group) => (
            <div key={group.title} className="space-y-2.5">
              <h3 className="text-xs font-bold tracking-wider text-gold-400 uppercase">
                {group.title}
              </h3>
              <div className="space-y-2">
                {group.items.map((item) => (
                  <Checkbox
                    key={item.key}
                    label={item.label}
                    checked={options[item.key]}
                    onChange={(e) => toggleOption(item.key, e.target.checked)}
                  />
                ))}
              </div>
            </div>
          ))}
        </div>
      </Card>

      <Card className="space-y-4 p-6">
        <div className="flex items-center gap-2">
          <ShieldCheck className="h-5 w-5 text-emerald-400" />
          <h2 className="text-lg font-bold text-white">3. VIN и верификация (опционально)</h2>
        </div>
        <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
          <Input
            label="VIN-номер (17 символов)"
            placeholder="Например: 1HGCM82633A004352"
            maxLength={17}
            value={vin}
            onChange={(e) => setVin(e.target.value.toUpperCase())}
            hint="Без букв I, O, Q"
          />
          <div className="space-y-1.5">
            <label className="block text-xs font-semibold text-zinc-300">
              Фото таблички VIN (только для модератора)
            </label>
            <label className="flex cursor-pointer items-center justify-between rounded-xl border border-dashed border-white/20 bg-obsidian-950/60 px-4 py-2.5 text-sm text-zinc-300 hover:border-gold-400/50">
              <span className="truncate">
                {vinPlateImage ? vinPlateImage.name : 'Прикрепить фото таблички VIN'}
              </span>
              <Upload className="h-4 w-4 shrink-0 text-gold-400" />
              <input
                type="file"
                accept="image/jpeg,image/png,image/webp"
                className="hidden"
                onChange={(e) => setVinPlateImage(e.target.files?.[0] ?? null)}
              />
            </label>
            <p className="text-[11px] text-zinc-500">
              Не публикуется в галерее. Автоматически удаляется через 24 часа после модерации; лот получает значок «VIN подтверждён».
            </p>
          </div>
        </div>
      </Card>

      <Card className="space-y-4 p-6">
        <h2 className="text-lg font-bold text-white">4. Параметры торгов</h2>
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <Input label="Стартовая цена ($) *" type="number" min={100} value={startPrice} onChange={(e) => setStartPrice(e.target.value)} required />
          <Input label="Шаг ставки ($) *" type="number" min={50} value={bidStep} onChange={(e) => setBidStep(e.target.value)} required />
          <Input label="Резервная цена ($)" type="number" min={0} placeholder="Без резерва" value={reservePrice} onChange={(e) => setReservePrice(e.target.value)} hint="Скрыта от участников" />
          <Select label="Длительность торгов" value={durationHours} onChange={(e) => setDurationHours(e.target.value)} options={DURATION_OPTIONS} />
        </div>
        <Input
          label="Желаемая дата старта (опционально)"
          type="datetime-local"
          value={requestedStartLocal}
          onChange={(e) => setRequestedStartLocal(e.target.value)}
          hint="Если не указывать, модератор сможет запустить торги сразу после проверки."
        />
      </Card>

      <Card className="space-y-4 p-6">
        <h2 className="text-lg font-bold text-white">5. Фотографии автомобиля *</h2>
        <ImageDropzone files={images} onChange={setImages} maxFiles={20} />
      </Card>

      <div className="flex justify-end gap-3">
        <Button type="button" variant="ghost" onClick={() => navigate('/auctions')}>
          Отмена
        </Button>
        <Button type="submit" isLoading={createMutation.isPending || createSessionMutation.isPending} leftIcon={<Gavel className="h-4 w-4" />}>
          Перейти к оплате задатка ($50)
        </Button>
      </div>
    </form>
  );
}
