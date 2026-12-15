import { z } from 'zod';
import { apiFetch } from '@/shared/api/httpClient';
import {
  carImageSchema,
  carSchema,
  pagedCarsSchema,
  type Car,
  type CarImage,
  type CarSearchCriteria,
  type CreateCarPayload,
  type PagedCars,
  type UpdateCarPayload,
} from '@/features/listings/types/carTypes';

export const carsApi = {
  getActiveCount: (signal?: AbortSignal) =>
    apiFetch<number>('/api/v1/cars/count', {
      schema: z.number(),
      signal,
    }),

  search: (criteria: CarSearchCriteria, signal?: AbortSignal) =>
    apiFetch<PagedCars>('/api/v1/cars/search', {
      method: 'POST',
      body: criteria,
      schema: pagedCarsSchema,
      signal,
    }),

  getById: (id: string, signal?: AbortSignal) =>
    apiFetch<Car>(`/api/v1/cars/${id}`, {
      schema: carSchema,
      signal,
    }),

  getMyCars: (page = 1, pageSize = 20, signal?: AbortSignal) =>
    apiFetch<PagedCars>(`/api/v1/cars/my?page=${page}&pageSize=${pageSize}`, {
      schema: pagedCarsSchema,
      signal,
    }),

  create: (payload: CreateCarPayload) =>
    apiFetch<Car>('/api/v1/cars', {
      method: 'POST',
      body: payload,
      schema: carSchema,
    }),

  createWithImages: (payload: CreateCarPayload, images: File[]) => {
    const formData = new FormData();
    formData.append('data', JSON.stringify(payload));
    for (const file of images) {
      formData.append('images', file);
    }

    return apiFetch<Car>('/api/v1/cars/with-images', {
      method: 'POST',
      body: formData,
      schema: carSchema,
    });
  },

  update: (id: string, payload: UpdateCarPayload) =>
    apiFetch<Car>(`/api/v1/cars/${id}`, {
      method: 'PUT',
      body: payload,
      schema: carSchema,
    }),

  hide: (id: string) =>
    apiFetch<void>(`/api/v1/cars/${id}/hide`, {
      method: 'PATCH',
    }),

  unhide: (id: string) =>
    apiFetch<void>(`/api/v1/cars/${id}/unhide`, {
      method: 'PATCH',
    }),

  markSold: (id: string) =>
    apiFetch<void>(`/api/v1/cars/${id}/sold`, {
      method: 'PATCH',
    }),

  remove: (id: string) =>
    apiFetch<void>(`/api/v1/cars/${id}`, {
      method: 'DELETE',
    }),

  addImages: (id: string, images: File[]) => {
    const formData = new FormData();
    for (const file of images) {
      formData.append('images', file);
    }

    return apiFetch<CarImage[]>(`/api/v1/cars/${id}/images`, {
      method: 'POST',
      body: formData,
      schema: z.array(carImageSchema),
    });
  },

  removeImage: (carId: string, imageId: string) =>
    apiFetch<void>(`/api/v1/cars/${carId}/images/${imageId}`, {
      method: 'DELETE',
    }),

  setMainImage: (carId: string, imageId: string) =>
    apiFetch<void>(`/api/v1/cars/${carId}/images/${imageId}/main`, {
      method: 'PATCH',
    }),
};
