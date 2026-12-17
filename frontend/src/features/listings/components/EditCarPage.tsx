import { useEffect, useMemo, useRef, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { ArrowLeft, CarFront, Save, Star, Trash2, Upload } from 'lucide-react';
import { MAX_CAR_IMAGES } from '@/shared/config/carConstants';
import { Badge, Button, Card, EmptyState, Skeleton } from '@/shared/ui';
import { UnsavedChangesPrompt } from '@/shared/ui/UnsavedChangesPrompt';
import { useAuth } from '@/features/auth/hooks/AuthContext';
import { LocationCascadeSelect } from '@/features/catalog/components/LocationCascadeSelect';
import { useRegions } from '@/features/catalog/hooks/useCatalogQueries';
import { CarFormFields } from '@/features/listings/components/CarFormFields';
import { ImageDropzone } from '@/features/listings/components/ImageDropzone';
import {
  useCarImagesMutations,
  useUpdateCarMutation,
} from '@/features/listings/hooks/useCarMutations';
import { useCarById } from '@/features/listings/hooks/useCarsQueries';
import {
  editCarFormSchema,
  type EditCarFormValues,
} from '@/features/listings/types/carFormSchema';
import { getCarTitle } from '@/features/listings/types/carTypes';

export function EditCarPage() {
  const { id } = useParams<{ id: string }>();
  const carId = id ?? '';
  const navigate = useNavigate();
  const { user, isAdmin } = useAuth();

  const carQuery = useCarById(id);
  const updateCar = useUpdateCarMutation(carId);
  const { addImages, removeImage, setMainImage } = useCarImagesMutations(carId);
  const regionsQuery = useRegions();

  const hasInitializedRegionRef = useRef(false);
  const isSavedRef = useRef(false);
  const [selectedRegionId, setSelectedRegionId] = useState('');
  const [newFiles, setNewFiles] = useState<File[]>([]);

  const formValues = useMemo<EditCarFormValues | undefined>(() => {
    const car = carQuery.data;
    if (!car) return undefined;
    return {
      price: car.price,
      engineVolume: car.engineVolume,
      transmissionType: car.transmissionType as EditCarFormValues['transmissionType'],
      bodyType: car.bodyType as EditCarFormValues['bodyType'],
      engineType: car.engineType as EditCarFormValues['engineType'],
      driveTrain: car.driveTrain as EditCarFormValues['driveTrain'],
      enginePower: car.enginePower,
      mileage: car.mileage,
      prodYear: car.prodYear,
      color: car.color,
      interiorColor: car.interiorColor,
      interiorMaterial: car.interiorMaterial,
      description: car.description,
      carState: car.carState,
      registrationCountry: car.registrationCountry,
      cityId: car.cityId,
      options: car.options,
    };
  }, [carQuery.data]);

  const {
    register,
    handleSubmit,
    watch,
    setValue,
    formState: { errors, isDirty, isSubmitting },
  } = useForm<EditCarFormValues>({
    resolver: zodResolver(editCarFormSchema),
    values: formValues,
    resetOptions: {
      keepDirtyValues: true,
    },
  });

  // Initialize region dropdown once from car.regionId (with regionName fallback)
  useEffect(() => {
    const car = carQuery.data;
    if (hasInitializedRegionRef.current || !car) return;
    if (car.regionId) {
      hasInitializedRegionRef.current = true;
      setSelectedRegionId(car.regionId);
      return;
    }
    if (!regionsQuery.data) return;
    hasInitializedRegionRef.current = true;
    if (car.regionName) {
      const normalized = car.regionName.trim().toLowerCase();
      const matchedRegion = regionsQuery.data.find((r) => r.name.trim().toLowerCase() === normalized);
      if (matchedRegion) {
        setSelectedRegionId(matchedRegion.id);
      }
    }
  }, [carQuery.data, regionsQuery.data]);

  if (carQuery.isPending) {
    return (
      <div className="mx-auto max-w-5xl space-y-4">
        <Skeleton className="h-10 w-64" />
        <Skeleton className="h-64 w-full" />
        <Skeleton className="h-64 w-full" />
      </div>
    );
  }

  const car = carQuery.data;
  if (!car) {
    return (
      <EmptyState
        icon={<CarFront className="h-7 w-7" />}
        title="Объявление не найдено"
        action={
          <Link to="/profile">
            <Button>К моим объявлениям</Button>
          </Link>
        }
      />
    );
  }

  const canEdit = Boolean(user && (user.id === car.sellerId || isAdmin));
  if (!canEdit) {
    return (
      <EmptyState
        icon={<CarFront className="h-7 w-7" />}
        title="Нет прав на редактирование"
        description="Редактировать объявление может только его владелец или администратор."
        action={
          <Link to={`/cars/${car.id}`}>
            <Button variant="secondary">Вернуться к объявлению</Button>
          </Link>
        }
      />
    );
  }

  const cityId = watch('cityId') ?? '';
  const priceValue = Number(watch('price')) || 0;
  const descriptionLength = (watch('description') ?? '').length;
  const remainingSlots = Math.max(0, MAX_CAR_IMAGES - car.images.length);
  const targetCarId = car.id;

  async function onSubmit(values: EditCarFormValues) {
    await updateCar.mutateAsync(values);
    isSavedRef.current = true;
    navigate(`/cars/${targetCarId}`);
  }

  const hasUnsavedChanges = (isDirty || newFiles.length > 0) && !isSubmitting && !updateCar.isPending;

  async function handleUploadNewImages() {
    if (newFiles.length === 0) return;
    await addImages.mutateAsync(newFiles);
    setNewFiles([]);
  }

  return (
    <div className="mx-auto max-w-5xl space-y-6">
      <UnsavedChangesPrompt when={hasUnsavedChanges} bypass={() => isSavedRef.current} />
      <div>
        <Link
          to={`/cars/${car.id}`}
          className="mb-2 inline-flex items-center gap-1.5 text-xs font-semibold text-zinc-400 transition-colors hover:text-gold-300"
        >
          <ArrowLeft className="h-3.5 w-3.5" />
          К объявлению
        </Link>
        <h1 className="text-2xl font-extrabold text-white sm:text-3xl">
          Редактирование: {getCarTitle(car)}
        </h1>
        {car.generationName && (
          <p className="mt-1 text-sm text-zinc-400">{car.generationName}</p>
        )}
      </div>

      <Card className="space-y-5 p-6">
        <div>
          <h2 className="text-base font-bold text-gold-300">
            Фотографии ({car.images.length} / {MAX_CAR_IMAGES})
          </h2>
          <p className="mt-0.5 text-xs text-zinc-400">
            Управляйте загруженными снимками, выбирайте главное фото или добавляйте новые
          </p>
        </div>

        {car.images.length > 0 && (
          <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 md:grid-cols-4">
            {car.images.map((img) => (
              <div
                key={img.id}
                className="group relative aspect-[4/3] overflow-hidden rounded-xl border border-white/10 bg-obsidian-950"
              >
                <img src={img.imageUrl} alt="Фото авто" className="h-full w-full object-cover" />
                {img.isMain && (
                  <Badge variant="gold" className="absolute top-2 left-2 bg-obsidian-950/90">
                    <Star className="h-3 w-3 fill-current" />
                    Главное
                  </Badge>
                )}
                <div className="absolute inset-x-0 bottom-0 flex items-center justify-end gap-1.5 bg-gradient-to-t from-black/85 to-transparent p-2">
                  {!img.isMain && (
                    <button
                      type="button"
                      disabled={setMainImage.isPending}
                      onClick={() => setMainImage.mutate(img.id)}
                      title="Сделать главным"
                      className="flex h-8 cursor-pointer items-center gap-1 rounded-lg bg-obsidian-900/90 px-2 text-xs font-semibold text-gold-300 transition-colors hover:bg-gold-400 hover:text-obsidian-950"
                    >
                      <Star className="h-3.5 w-3.5" />
                      Главное
                    </button>
                  )}
                  <button
                    type="button"
                    disabled={removeImage.isPending}
                    onClick={() => removeImage.mutate(img.id)}
                    aria-label="Удалить фото"
                    className="flex h-8 w-8 cursor-pointer items-center justify-center rounded-lg bg-obsidian-900/90 text-red-300 transition-colors hover:bg-red-500 hover:text-white"
                  >
                    <Trash2 className="h-3.5 w-3.5" />
                  </button>
                </div>
              </div>
            ))}
          </div>
        )}

        {remainingSlots > 0 && (
          <div className="space-y-3 border-t border-white/8 pt-4">
            <ImageDropzone
              files={newFiles}
              onChange={setNewFiles}
              maxFiles={remainingSlots}
              disabled={addImages.isPending}
            />
            {newFiles.length > 0 && (
              <div className="flex justify-end">
                <Button
                  type="button"
                  variant="gold"
                  isLoading={addImages.isPending}
                  leftIcon={<Upload className="h-4 w-4" />}
                  onClick={handleUploadNewImages}
                >
                  Загрузить выбранные фото ({newFiles.length})
                </Button>
              </div>
            )}
          </div>
        )}
      </Card>

      <form onSubmit={handleSubmit(onSubmit)} className="space-y-6" noValidate>
        <Card className="space-y-4 p-6">
          <h2 className="text-base font-bold text-gold-300">Местоположение</h2>
          <LocationCascadeSelect
            layout="grid"
            required
            allowAllCitiesWithoutRegion
            regionId={selectedRegionId}
            cityId={cityId}
            cityError={errors.cityId?.message}
            onRegionChange={(nextRegionId) => {
              setSelectedRegionId(nextRegionId);
              if (nextRegionId) {
                setValue('cityId', '', { shouldValidate: false });
              }
            }}
            onCityChange={(nextCityId) =>
              setValue('cityId', nextCityId, { shouldValidate: true })
            }
          />
        </Card>

        <CarFormFields
          registerField={(name) => register(name)}
          errors={errors}
          priceValue={priceValue}
          descriptionLength={descriptionLength}
        />

        <div className="flex flex-wrap items-center justify-end gap-3 pb-6">
          <Link to={`/cars/${car.id}`}>
            <Button type="button" variant="secondary" size="lg">
              Отмена
            </Button>
          </Link>
          <Button
            type="submit"
            size="lg"
            isLoading={updateCar.isPending}
            leftIcon={<Save className="h-4 w-4" />}
          >
            Сохранить изменения
          </Button>
        </div>
      </form>
    </div>
  );
}
