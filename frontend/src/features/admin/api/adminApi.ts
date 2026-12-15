import { apiFetch } from '@/shared/api/httpClient';
import { createPagedResultSchema, type PagedResult } from '@/shared/api/schemas';
import type { CarStatusValue, RoleTypeValue } from '@/shared/config/carConstants';
import { userProfileSchema, type UserProfile } from '@/features/auth/types/authTypes';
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
import { pagedCarsSchema, type PagedCars } from '@/features/listings/types/carTypes';

const pagedUsersSchema = createPagedResultSchema(userProfileSchema);

export const adminApi = {
  getCars: (status: CarStatusValue | undefined, page: number, pageSize = 15, signal?: AbortSignal) => {
    const query = new URLSearchParams({
      page: String(page),
      pageSize: String(pageSize),
    });
    if (status !== undefined) {
      query.set('status', String(status));
    }
    return apiFetch<PagedCars>(`/api/v1/admin/cars?${query.toString()}`, {
      schema: pagedCarsSchema,
      signal,
    });
  },

  getUsers: (page: number, pageSize = 20, signal?: AbortSignal) =>
    apiFetch<PagedResult<UserProfile>>(
      `/api/v1/admin/users?page=${page}&pageSize=${pageSize}`,
      {
        schema: pagedUsersSchema,
        signal,
      },
    ),

  updateUserRoles: (userId: string, roles: RoleTypeValue[]) =>
    apiFetch<UserProfile>(`/api/v1/admin/users/${userId}/roles`, {
      method: 'PUT',
      body: { roles },
      schema: userProfileSchema,
    }),

  // Brands
  createBrand: (name: string, image: File) => {
    const fd = new FormData();
    fd.append('name', name);
    fd.append('image', image);
    return apiFetch<Brand>('/api/v1/brands', { method: 'POST', body: fd, schema: brandSchema });
  },

  updateBrand: (id: string, name: string, image?: File | null) => {
    const fd = new FormData();
    fd.append('name', name);
    if (image) fd.append('image', image);
    return apiFetch<Brand>(`/api/v1/brands/${id}`, { method: 'PUT', body: fd, schema: brandSchema });
  },

  deleteBrand: (id: string) => apiFetch<void>(`/api/v1/brands/${id}`, { method: 'DELETE' }),

  // Models
  createModel: (name: string, brandId: string) =>
    apiFetch<CarModel>('/api/v1/models', {
      method: 'POST',
      body: { name, brandId },
      schema: modelSchema,
    }),

  updateModel: (id: string, name: string) =>
    apiFetch<CarModel>(`/api/v1/models/${id}`, {
      method: 'PUT',
      body: { name },
      schema: modelSchema,
    }),

  deleteModel: (id: string) => apiFetch<void>(`/api/v1/models/${id}`, { method: 'DELETE' }),

  // Generations
  createGeneration: (payload: {
    name: string;
    restyling: boolean;
    startYear: number;
    endYear: number;
    modelId: string;
    image: File;
  }) => {
    const fd = new FormData();
    fd.append('name', payload.name);
    fd.append('restyling', String(payload.restyling));
    fd.append('startYear', String(payload.startYear));
    fd.append('endYear', String(payload.endYear));
    fd.append('modelId', payload.modelId);
    fd.append('image', payload.image);
    return apiFetch<Generation>('/api/v1/generations', {
      method: 'POST',
      body: fd,
      schema: generationSchema,
    });
  },

  updateGeneration: (
    id: string,
    payload: {
      name: string;
      restyling: boolean;
      startYear: number;
      endYear: number;
      image?: File | null;
    },
  ) => {
    const fd = new FormData();
    fd.append('name', payload.name);
    fd.append('restyling', String(payload.restyling));
    fd.append('startYear', String(payload.startYear));
    fd.append('endYear', String(payload.endYear));
    if (payload.image) fd.append('image', payload.image);
    return apiFetch<Generation>(`/api/v1/generations/${id}`, {
      method: 'PUT',
      body: fd,
      schema: generationSchema,
    });
  },

  deleteGeneration: (id: string) =>
    apiFetch<void>(`/api/v1/generations/${id}`, { method: 'DELETE' }),

  // Regions
  createRegion: (name: string) =>
    apiFetch<Region>('/api/v1/regions', {
      method: 'POST',
      body: { name },
      schema: regionSchema,
    }),

  updateRegion: (id: string, name: string) =>
    apiFetch<Region>(`/api/v1/regions/${id}`, {
      method: 'PUT',
      body: { name },
      schema: regionSchema,
    }),

  deleteRegion: (id: string) => apiFetch<void>(`/api/v1/regions/${id}`, { method: 'DELETE' }),

  // Cities
  createCity: (name: string, regionId: string) =>
    apiFetch<City>('/api/v1/cities', {
      method: 'POST',
      body: { name, regionId },
      schema: citySchema,
    }),

  updateCity: (id: string, name: string, regionId: string) =>
    apiFetch<City>(`/api/v1/cities/${id}`, {
      method: 'PUT',
      body: { name, regionId },
      schema: citySchema,
    }),

  deleteCity: (id: string) => apiFetch<void>(`/api/v1/cities/${id}`, { method: 'DELETE' }),
};
