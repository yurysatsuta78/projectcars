import { useQuery } from '@tanstack/react-query';
import { catalogApi } from '@/features/catalog/api/catalogApi';

const CATALOG_STALE_TIME_MS = 10 * 60 * 1000;

export const CATALOG_QUERY_KEYS = {
  all: ['catalog'] as const,
  brands: () => ['catalog', 'brands'] as const,
  models: (brandId?: string) => ['catalog', 'models', brandId ?? 'all'] as const,
  generations: (modelId?: string) => ['catalog', 'generations', modelId ?? 'all'] as const,
  regions: () => ['catalog', 'regions'] as const,
  cities: (regionId?: string) => ['catalog', 'cities', regionId ?? 'all'] as const,
};

export function useBrands() {
  return useQuery({
    queryKey: CATALOG_QUERY_KEYS.brands(),
    queryFn: ({ signal }) => catalogApi.getBrands(signal),
    staleTime: CATALOG_STALE_TIME_MS,
  });
}

export function useModels(brandId?: string, enabled = true) {
  return useQuery({
    queryKey: CATALOG_QUERY_KEYS.models(brandId),
    queryFn: ({ signal }) => catalogApi.getModels(brandId, signal),
    enabled,
    staleTime: CATALOG_STALE_TIME_MS,
  });
}

export function useGenerations(modelId?: string, enabled = true) {
  return useQuery({
    queryKey: CATALOG_QUERY_KEYS.generations(modelId),
    queryFn: ({ signal }) => catalogApi.getGenerations(modelId, signal),
    enabled,
    staleTime: CATALOG_STALE_TIME_MS,
  });
}

export function useRegions() {
  return useQuery({
    queryKey: CATALOG_QUERY_KEYS.regions(),
    queryFn: ({ signal }) => catalogApi.getRegions(signal),
    staleTime: CATALOG_STALE_TIME_MS,
  });
}

export function useCities(regionId?: string, enabled = true) {
  return useQuery({
    queryKey: CATALOG_QUERY_KEYS.cities(regionId),
    queryFn: ({ signal }) => catalogApi.getCities(regionId, signal),
    enabled,
    staleTime: CATALOG_STALE_TIME_MS,
  });
}
