import { useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { ArrowLeft, PlusCircle } from 'lucide-react';
import { DEFAULT_CAR_OPTIONS } from '@/shared/config/carConstants';
import { Button, Card } from '@/shared/ui';
import { UnsavedChangesPrompt } from '@/shared/ui/UnsavedChangesPrompt';
import { LocationCascadeSelect } from '@/features/catalog/components/LocationCascadeSelect';
import { VehicleCascadeSelect } from '@/features/catalog/components/VehicleCascadeSelect';
import type { Generation } from '@/features/catalog/types/catalogTypes';
import { CarFormFields } from '@/features/listings/components/CarFormFields';
import { ImageDropzone } from '@/features/listings/components/ImageDropzone';
import { useCreateCarMutation } from '@/features/listings/hooks/useCarMutations';
import {
  createCarFormSchema,
  type CreateCarFormValues,
} from '@/features/listings/types/carFormSchema';

export function CreateCarPage() {
  const navigate = useNavigate();
  const createCar = useCreateCarMutation();

  const [selectedBrandId, setSelectedBrandId] = useState('');
  const [selectedModelId, setSelectedModelId] = useState('');
  const [selectedGeneration, setSelectedGeneration] = useState<Generation | undefined>(undefined);
  const [selectedRegionId, setSelectedRegionId] = useState('');
  const [files, setFiles] = useState<File[]>([]);
  const isSavedRef = useRef(false);

  const {
    register,
    handleSubmit,
    watch,
    setValue,
    setError,
    formState: { errors, isDirty, isSubmitting },
  } = useForm<CreateCarFormValues>({
    resolver: zodResolver(createCarFormSchema),
    defaultValues: {
      transmissionType: 'Автомат',
      bodyType: 'Седан',
      engineType: 'Бензин',
      driveTrain: 'Передний привод',
      color: 'Чёрный',
      interiorColor: 'Тёмный',
      interiorMaterial: 'Кожа',
      carState: 'С пробегом',
      registrationCountry: 'Беларусь',
      description: '',
      generationId: '',
      cityId: '',
      options: DEFAULT_CAR_OPTIONS,
    },
  });

  const generationId = watch('generationId');
  const cityId = watch('cityId');
  const priceValue = Number(watch('price')) || 0;
  const descriptionLength = (watch('description') ?? '').length;

  async function onSubmit(values: CreateCarFormValues) {
    if (
      selectedGeneration &&
      (values.prodYear < selectedGeneration.startYear || values.prodYear > selectedGeneration.endYear)
    ) {
      setError('prodYear', {
        type: 'manual',
        message: `Год должен быть в диапазоне ${selectedGeneration.startYear}–${selectedGeneration.endYear} для выбранного поколения`,
      });
      return;
    }

    const created = await createCar.mutateAsync({ payload: values, images: files });
    isSavedRef.current = true;
    navigate(`/cars/${created.id}`);
  }

  const hasUnsavedChanges = (isDirty || files.length > 0) && !isSubmitting && !createCar.isPending;

  return (
    <div className="mx-auto max-w-5xl space-y-6">
      <UnsavedChangesPrompt when={hasUnsavedChanges} bypass={() => isSavedRef.current} />
      <div className="flex items-center justify-between gap-4">
        <div>
          <button
            type="button"
            onClick={() => navigate(-1)}
            className="mb-2 inline-flex cursor-pointer items-center gap-1.5 text-xs font-semibold text-zinc-400 transition-colors hover:text-gold-300"
          >
            <ArrowLeft className="h-3.5 w-3.5" />
            Назад
          </button>
          <h1 className="text-2xl font-extrabold text-white sm:text-3xl">Подать объявление</h1>
          <p className="mt-1 text-sm text-zinc-400">
            Заполните параметры автомобиля и добавьте фотографии
          </p>
        </div>
      </div>

      <form onSubmit={handleSubmit(onSubmit)} className="space-y-6" noValidate>
        <Card className="space-y-5 p-6">
          <h2 className="text-base font-bold text-gold-300">Автомобиль и местоположение</h2>

          <VehicleCascadeSelect
            layout="grid"
            required
            brandId={selectedBrandId}
            modelId={selectedModelId}
            generationId={generationId}
            generationError={errors.generationId?.message}
            onBrandChange={(brandId) => {
              setSelectedBrandId(brandId);
              setSelectedModelId('');
              setSelectedGeneration(undefined);
              setValue('generationId', '', { shouldValidate: false });
            }}
            onModelChange={(modelId) => {
              setSelectedModelId(modelId);
              setSelectedGeneration(undefined);
              setValue('generationId', '', { shouldValidate: false });
            }}
            onGenerationChange={(nextGenId, gen) => {
              setSelectedGeneration(gen);
              setValue('generationId', nextGenId, { shouldValidate: true });
            }}
          />

          <div className="border-t border-white/8 pt-4">
            <LocationCascadeSelect
              layout="grid"
              required
              regionId={selectedRegionId}
              cityId={cityId}
              cityError={errors.cityId?.message}
              onRegionChange={(regionId) => {
                setSelectedRegionId(regionId);
                setValue('cityId', '', { shouldValidate: false });
              }}
              onCityChange={(nextCityId) =>
                setValue('cityId', nextCityId, { shouldValidate: true })
              }
            />
          </div>
        </Card>

        <CarFormFields
          registerField={(name) => register(name)}
          errors={errors}
          priceValue={priceValue}
          descriptionLength={descriptionLength}
          yearHint={
            selectedGeneration
              ? `Допустимые годы: ${selectedGeneration.startYear}–${selectedGeneration.endYear}`
              : undefined
          }
        />

        <Card className="space-y-4 p-6">
          <div>
            <h2 className="text-base font-bold text-gold-300">Фотографии</h2>
            <p className="mt-1 text-xs text-zinc-400">
              Первое загруженное фото станет главным в каталоге. Можно добавить до 10 снимков.
            </p>
          </div>
          <ImageDropzone files={files} onChange={setFiles} disabled={createCar.isPending} />
        </Card>

        <div className="flex flex-wrap items-center justify-end gap-3 pb-6">
          <Button type="button" variant="secondary" size="lg" onClick={() => navigate(-1)}>
            Отмена
          </Button>
          <Button
            type="submit"
            size="lg"
            isLoading={createCar.isPending}
            leftIcon={<PlusCircle className="h-4.5 w-4.5" />}
          >
            Опубликовать объявление
          </Button>
        </div>
      </form>
    </div>
  );
}
