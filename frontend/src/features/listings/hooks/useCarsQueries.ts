import { useQuery, keepPreviousData } from '@tanstack/react-query';
import { carsApi } from '@/features/listings/api/carsApi';
import type { CarSearchCriteria } from '@/features/listings/types/carTypes';

export const CARS_QUERY_KEYS = {
  all: ['cars'] as const,
  count: () => ['cars', 'count'] as const,
  search: (criteria: CarSearchCriteria) => ['cars', 'search', criteria] as const,
  detail: (id: string) => ['cars', 'detail', id] as const,
  my: (page: number, pageSize: number) => ['my-cars', page, pageSize] as const,
};

export function useActiveCarsCount() {
  return useQuery({
    queryKey: CARS_QUERY_KEYS.count(),
    queryFn: ({ signal }) => carsApi.getActiveCount(signal),
    staleTime: 60 * 1000,
  });
}

export function useSearchCars(criteria: CarSearchCriteria) {
  return useQuery({
    queryKey: CARS_QUERY_KEYS.search(criteria),
    queryFn: ({ signal }) => carsApi.search(criteria, signal),
    placeholderData: keepPreviousData,
  });
}

export function useCarById(id: string | undefined) {
  return useQuery({
    queryKey: CARS_QUERY_KEYS.detail(id ?? ''),
    queryFn: ({ signal }) => carsApi.getById(id!, signal),
    enabled: Boolean(id),
  });
}

export function useMyCars(page: number, pageSize = 12) {
  return useQuery({
    queryKey: CARS_QUERY_KEYS.my(page, pageSize),
    queryFn: ({ signal }) => carsApi.getMyCars(page, pageSize, signal),
    placeholderData: keepPreviousData,
  });
}
