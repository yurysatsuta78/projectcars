import { z } from 'zod';
import { apiFetch } from '@/shared/api/httpClient';
import { pagedCarsSchema, type PagedCars } from '@/features/listings/types/carTypes';

export const favouritesApi = {
  getList: (page = 1, pageSize = 20, signal?: AbortSignal) =>
    apiFetch<PagedCars>(`/api/v1/favourites?page=${page}&pageSize=${pageSize}`, {
      schema: pagedCarsSchema,
      signal,
    }),

  getIds: (signal?: AbortSignal) =>
    apiFetch<string[]>('/api/v1/favourites/ids', {
      schema: z.array(z.string().uuid()),
      signal,
    }),

  add: (carId: string) =>
    apiFetch<void>(`/api/v1/favourites/${carId}`, {
      method: 'POST',
    }),

  remove: (carId: string) =>
    apiFetch<void>(`/api/v1/favourites/${carId}`, {
      method: 'DELETE',
    }),
};
