import { useMutation, useQueryClient } from '@tanstack/react-query';
import { getErrorMessage } from '@/shared/api/errors';
import { useToast } from '@/shared/ui';
import { adminApi } from '@/features/admin/api/adminApi';
import { CATALOG_QUERY_KEYS } from '@/features/catalog/hooks/useCatalogQueries';

export function useAdminCatalogMutations() {
  const queryClient = useQueryClient();
  const toast = useToast();

  const invalidate = () => queryClient.invalidateQueries({ queryKey: CATALOG_QUERY_KEYS.all });

  const createBrand = useMutation({
    mutationFn: ({ name, image }: { name: string; image: File }) => adminApi.createBrand(name, image),
    onSuccess: () => {
      void invalidate();
      toast.success('Марка добавлена');
    },
    onError: (err) => toast.error('Ошибка создания марки', getErrorMessage(err)),
  });

  const updateBrand = useMutation({
    mutationFn: ({ id, name, image }: { id: string; name: string; image?: File | null }) =>
      adminApi.updateBrand(id, name, image),
    onSuccess: () => {
      void invalidate();
      toast.success('Марка обновлена');
    },
    onError: (err) => toast.error('Ошибка обновления марки', getErrorMessage(err)),
  });

  const deleteBrand = useMutation({
    mutationFn: (id: string) => adminApi.deleteBrand(id),
    onSuccess: () => {
      void invalidate();
      toast.success('Марка удалена');
    },
    onError: (err) => toast.error('Ошибка удаления марки', getErrorMessage(err)),
  });

  const createModel = useMutation({
    mutationFn: ({ name, brandId }: { name: string; brandId: string }) =>
      adminApi.createModel(name, brandId),
    onSuccess: () => {
      void invalidate();
      toast.success('Модель добавлена');
    },
    onError: (err) => toast.error('Ошибка создания модели', getErrorMessage(err)),
  });

  const updateModel = useMutation({
    mutationFn: ({ id, name }: { id: string; name: string }) => adminApi.updateModel(id, name),
    onSuccess: () => {
      void invalidate();
      toast.success('Модель обновлена');
    },
    onError: (err) => toast.error('Ошибка обновления модели', getErrorMessage(err)),
  });

  const deleteModel = useMutation({
    mutationFn: (id: string) => adminApi.deleteModel(id),
    onSuccess: () => {
      void invalidate();
      toast.success('Модель удалена');
    },
    onError: (err) => toast.error('Ошибка удаления модели', getErrorMessage(err)),
  });

  const createGeneration = useMutation({
    mutationFn: (payload: {
      name: string;
      restyling: boolean;
      startYear: number;
      endYear: number;
      modelId: string;
      image: File;
    }) => adminApi.createGeneration(payload),
    onSuccess: () => {
      void invalidate();
      toast.success('Поколение добавлено');
    },
    onError: (err) => toast.error('Ошибка создания поколения', getErrorMessage(err)),
  });

  const updateGeneration = useMutation({
    mutationFn: ({
      id,
      ...payload
    }: {
      id: string;
      name: string;
      restyling: boolean;
      startYear: number;
      endYear: number;
      image?: File | null;
    }) => adminApi.updateGeneration(id, payload),
    onSuccess: () => {
      void invalidate();
      toast.success('Поколение обновлено');
    },
    onError: (err) => toast.error('Ошибка обновления поколения', getErrorMessage(err)),
  });

  const deleteGeneration = useMutation({
    mutationFn: (id: string) => adminApi.deleteGeneration(id),
    onSuccess: () => {
      void invalidate();
      toast.success('Поколение удалено');
    },
    onError: (err) => toast.error('Ошибка удаления поколения', getErrorMessage(err)),
  });

  const createRegion = useMutation({
    mutationFn: (name: string) => adminApi.createRegion(name),
    onSuccess: () => {
      void invalidate();
      toast.success('Регион добавлен');
    },
    onError: (err) => toast.error('Ошибка создания региона', getErrorMessage(err)),
  });

  const updateRegion = useMutation({
    mutationFn: ({ id, name }: { id: string; name: string }) => adminApi.updateRegion(id, name),
    onSuccess: () => {
      void invalidate();
      toast.success('Регион обновлён');
    },
    onError: (err) => toast.error('Ошибка обновления региона', getErrorMessage(err)),
  });

  const deleteRegion = useMutation({
    mutationFn: (id: string) => adminApi.deleteRegion(id),
    onSuccess: () => {
      void invalidate();
      toast.success('Регион удалён');
    },
    onError: (err) => toast.error('Ошибка удаления региона', getErrorMessage(err)),
  });

  const createCity = useMutation({
    mutationFn: ({ name, regionId }: { name: string; regionId: string }) =>
      adminApi.createCity(name, regionId),
    onSuccess: () => {
      void invalidate();
      toast.success('Город добавлен');
    },
    onError: (err) => toast.error('Ошибка создания города', getErrorMessage(err)),
  });

  const updateCity = useMutation({
    mutationFn: ({ id, name, regionId }: { id: string; name: string; regionId: string }) =>
      adminApi.updateCity(id, name, regionId),
    onSuccess: () => {
      void invalidate();
      toast.success('Город обновлён');
    },
    onError: (err) => toast.error('Ошибка обновления города', getErrorMessage(err)),
  });

  const deleteCity = useMutation({
    mutationFn: (id: string) => adminApi.deleteCity(id),
    onSuccess: () => {
      void invalidate();
      toast.success('Город удалён');
    },
    onError: (err) => toast.error('Ошибка удаления города', getErrorMessage(err)),
  });

  return {
    createBrand,
    updateBrand,
    deleteBrand,
    createModel,
    updateModel,
    deleteModel,
    createGeneration,
    updateGeneration,
    deleteGeneration,
    createRegion,
    updateRegion,
    deleteRegion,
    createCity,
    updateCity,
    deleteCity,
  };
}
