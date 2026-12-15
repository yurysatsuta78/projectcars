import { useMutation, useQueryClient } from '@tanstack/react-query';
import { getErrorMessage } from '@/shared/api/errors';
import { useToast } from '@/shared/ui';
import { carsApi } from '@/features/listings/api/carsApi';
import { CARS_QUERY_KEYS } from '@/features/listings/hooks/useCarsQueries';
import type { Car, CreateCarPayload, UpdateCarPayload } from '@/features/listings/types/carTypes';

export function useCarStatusActions() {
  const queryClient = useQueryClient();
  const toast = useToast();

  const invalidateAll = (carId?: string) => {
    void queryClient.invalidateQueries({ queryKey: CARS_QUERY_KEYS.all });
    void queryClient.invalidateQueries({ queryKey: ['my-cars'] });
    void queryClient.invalidateQueries({ queryKey: ['favourites'] });
    void queryClient.invalidateQueries({ queryKey: ['admin', 'cars'] });
    if (carId) {
      void queryClient.invalidateQueries({ queryKey: CARS_QUERY_KEYS.detail(carId) });
    }
  };

  const hideMutation = useMutation({
    mutationFn: (id: string) => carsApi.hide(id),
    onSuccess: (_data, id) => {
      invalidateAll(id);
      toast.info('Объявление скрыто из поиска');
    },
    onError: (err) => toast.error('Не удалось скрыть объявление', getErrorMessage(err)),
  });

  const unhideMutation = useMutation({
    mutationFn: (id: string) => carsApi.unhide(id),
    onSuccess: (_data, id) => {
      invalidateAll(id);
      toast.success('Объявление снова активно');
    },
    onError: (err) => toast.error('Не удалось активировать объявление', getErrorMessage(err)),
  });

  const markSoldMutation = useMutation({
    mutationFn: (id: string) => carsApi.markSold(id),
    onSuccess: (_data, id) => {
      invalidateAll(id);
      toast.success('Автомобиль отмечен как проданный');
    },
    onError: (err) => toast.error('Не удалось изменить статус', getErrorMessage(err)),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => carsApi.remove(id),
    onSuccess: (_data, id) => {
      invalidateAll(id);
      toast.success('Объявление удалено');
    },
    onError: (err) => toast.error('Не удалось удалить объявление', getErrorMessage(err)),
  });

  return {
    hideMutation,
    unhideMutation,
    markSoldMutation,
    deleteMutation,
  };
}

export function useCreateCarMutation() {
  const queryClient = useQueryClient();
  const toast = useToast();

  return useMutation({
    mutationFn: ({ payload, images }: { payload: CreateCarPayload; images: File[] }) =>
      images.length > 0
        ? carsApi.createWithImages(payload, images)
        : carsApi.create(payload),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: CARS_QUERY_KEYS.all });
      void queryClient.invalidateQueries({ queryKey: ['my-cars'] });
      toast.success('Объявление опубликовано!');
    },
    onError: (err) => toast.error('Ошибка публикации', getErrorMessage(err)),
  });
}

export function useUpdateCarMutation(carId: string) {
  const queryClient = useQueryClient();
  const toast = useToast();

  return useMutation({
    mutationFn: (payload: UpdateCarPayload) => carsApi.update(carId, payload),
    onSuccess: (updated) => {
      queryClient.setQueryData(CARS_QUERY_KEYS.detail(carId), updated);
      void queryClient.invalidateQueries({ queryKey: CARS_QUERY_KEYS.all });
      void queryClient.invalidateQueries({ queryKey: ['my-cars'] });
      toast.success('Изменения сохранены');
    },
    onError: (err) => toast.error('Не удалось обновить объявление', getErrorMessage(err)),
  });
}

export function useCarImagesMutations(carId: string) {
  const queryClient = useQueryClient();
  const toast = useToast();

  const invalidate = () => {
    void queryClient.invalidateQueries({ queryKey: CARS_QUERY_KEYS.detail(carId) });
    void queryClient.invalidateQueries({ queryKey: CARS_QUERY_KEYS.all });
    void queryClient.invalidateQueries({ queryKey: ['my-cars'] });
  };

  const addImages = useMutation({
    mutationFn: (files: File[]) => carsApi.addImages(carId, files),
    onSuccess: (addedImages) => {
      queryClient.setQueryData<Car>(CARS_QUERY_KEYS.detail(carId), (prev) =>
        prev ? { ...prev, images: [...prev.images, ...addedImages] } : prev,
      );
      invalidate();
      toast.success('Фотографии добавлены');
    },
    onError: (err) => toast.error('Ошибка загрузки фото', getErrorMessage(err)),
  });

  const removeImage = useMutation({
    mutationFn: (imageId: string) => carsApi.removeImage(carId, imageId),
    onSuccess: () => {
      invalidate();
      toast.info('Фотография удалена');
    },
    onError: (err) => toast.error('Не удалось удалить фото', getErrorMessage(err)),
  });

  const setMainImage = useMutation({
    mutationFn: (imageId: string) => carsApi.setMainImage(carId, imageId),
    onSuccess: () => {
      invalidate();
      toast.success('Главное фото обновлено');
    },
    onError: (err) => toast.error('Не удалось назначить главное фото', getErrorMessage(err)),
  });

  return { addImages, removeImage, setMainImage };
}
