import { useMemo } from 'react';
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { getErrorMessage } from '@/shared/api/errors';
import { useToast } from '@/shared/ui';
import { useAuth } from '@/features/auth/hooks/AuthContext';
import { favouritesApi } from '@/features/favourites/api/favouritesApi';
import type { PagedCars } from '@/features/listings/types/carTypes';

export const FAVOURITES_QUERY_KEYS = {
  all: ['favourites'] as const,
  lists: () => ['favourites', 'list'] as const,
  list: (page: number, pageSize: number) => ['favourites', 'list', page, pageSize] as const,
  ids: () => ['favourites', 'ids'] as const,
};

export function useFavouritesList(page: number, pageSize = 12) {
  const { isAuthenticated } = useAuth();

  return useQuery({
    queryKey: FAVOURITES_QUERY_KEYS.list(page, pageSize),
    queryFn: ({ signal }) => favouritesApi.getList(page, pageSize, signal),
    enabled: isAuthenticated,
    placeholderData: keepPreviousData,
  });
}

export function useFavouriteIds(): Set<string> {
  const { isAuthenticated } = useAuth();

  const query = useQuery({
    queryKey: FAVOURITES_QUERY_KEYS.ids(),
    queryFn: ({ signal }) => favouritesApi.getIds(signal),
    enabled: isAuthenticated,
    staleTime: 2 * 60 * 1000,
  });

  return useMemo(() => new Set(query.data ?? []), [query.data]);
}

export function useToggleFavourite() {
  const queryClient = useQueryClient();
  const { isAuthenticated } = useAuth();
  const toast = useToast();

  return useMutation({
    mutationFn: async ({
      carId,
      isCurrentlyFavourite,
    }: {
      carId: string;
      isCurrentlyFavourite: boolean;
    }) => {
      if (!isAuthenticated) {
        throw new Error('AUTH_REQUIRED');
      }
      if (isCurrentlyFavourite) {
        await favouritesApi.remove(carId);
      } else {
        await favouritesApi.add(carId);
      }
      return { carId, added: !isCurrentlyFavourite };
    },
    onMutate: async ({ carId, isCurrentlyFavourite }) => {
      if (!isAuthenticated) return undefined;

      await queryClient.cancelQueries({ queryKey: FAVOURITES_QUERY_KEYS.ids() });
      await queryClient.cancelQueries({ queryKey: FAVOURITES_QUERY_KEYS.lists() });

      const previousIds = queryClient.getQueryData<string[]>(FAVOURITES_QUERY_KEYS.ids());
      const previousLists = queryClient.getQueriesData<PagedCars>({
        queryKey: FAVOURITES_QUERY_KEYS.lists(),
      });

      queryClient.setQueryData<string[]>(FAVOURITES_QUERY_KEYS.ids(), (current = []) => {
        if (isCurrentlyFavourite) {
          return current.filter((id) => id !== carId);
        }
        return current.includes(carId) ? current : [carId, ...current];
      });

      if (isCurrentlyFavourite) {
        queryClient.setQueriesData<PagedCars>(
          { queryKey: FAVOURITES_QUERY_KEYS.lists() },
          (old) => {
            if (!old) return old;
            const filtered = old.items.filter((item) => item.id !== carId);
            if (filtered.length === old.items.length) return old;
            return {
              ...old,
              items: filtered,
              totalCount: Math.max(0, old.totalCount - 1),
            };
          },
        );
      }

      return { previousIds, previousLists };
    },
    onError: (err, _vars, context) => {
      if (context?.previousIds !== undefined) {
        queryClient.setQueryData(FAVOURITES_QUERY_KEYS.ids(), context.previousIds);
      }
      if (context?.previousLists) {
        for (const [queryKey, data] of context.previousLists) {
          queryClient.setQueryData(queryKey, data);
        }
      }
      if (err instanceof Error && err.message === 'AUTH_REQUIRED') {
        toast.info('Войдите в аккаунт', 'Чтобы сохранять объявления в избранное, авторизуйтесь.');
        return;
      }
      toast.error('Не удалось обновить избранное', getErrorMessage(err));
    },
    onSuccess: ({ added }) => {
      toast.success(added ? 'Добавлено в избранное' : 'Удалено из избранного');
    },
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: FAVOURITES_QUERY_KEYS.all });
    },
  });
}
