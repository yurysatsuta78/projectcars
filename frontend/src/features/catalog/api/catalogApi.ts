import { z } from 'zod';
import { apiFetch } from '@/shared/api/httpClient';
import {
  brandSchema,
  citySchema,
  generationSchema,
  modelSchema,
  regionSchema,
  type Brand,
  type CarModel,
  type City,
  type Generation,
  type Region,
} from '@/features/catalog/types/catalogTypes';

export const catalogApi = {
  getBrands: (signal?: AbortSignal) =>
    apiFetch<Brand[]>('/api/v1/brands', {
      schema: z.array(brandSchema),
      signal,
    }),

  getModels: (brandId?: string, signal?: AbortSignal) => {
    const path = brandId ? `/api/v1/brands/${brandId}/models` : '/api/v1/models';
    return apiFetch<CarModel[]>(path, {
      schema: z.array(modelSchema),
      signal,
    });
  },

  getGenerations: (modelId?: string, signal?: AbortSignal) => {
    const path = modelId ? `/api/v1/models/${modelId}/generations` : '/api/v1/generations';
    return apiFetch<Generation[]>(path, {
      schema: z.array(generationSchema),
      signal,
    });
  },

  getRegions: (signal?: AbortSignal) =>
    apiFetch<Region[]>('/api/v1/regions', {
      schema: z.array(regionSchema),
      signal,
    }),

  getCities: (regionId?: string, signal?: AbortSignal) => {
    const path = regionId ? `/api/v1/regions/${regionId}/cities` : '/api/v1/cities';
    return apiFetch<City[]>(path, {
      schema: z.array(citySchema),
      signal,
    });
  },
};
