import type { ReactNode } from 'react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { act, renderHook, waitFor } from '@testing-library/react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { ToastProvider } from '@/shared/ui';
import { AuthContext, type AuthContextValue } from '@/features/auth/hooks/authContextValue';
import { favouritesApi } from '@/features/favourites/api/favouritesApi';
import {
  FAVOURITES_QUERY_KEYS,
  useToggleFavourite,
} from '@/features/favourites/hooks/useFavourites';

function createWrapper(queryClient: QueryClient) {
  const authValue: AuthContextValue = {
    user: {
      id: '11111111-1111-1111-1111-111111111111',
      name: 'Тест',
      surname: 'Юзер',
      phoneNumber: '+375291234567',
      roles: ['User'],
    },
    isLoading: false,
    isAuthenticated: true,
    isAdmin: false,
    login: vi.fn(),
    register: vi.fn(),
    logout: vi.fn(),
    setUser: vi.fn(),
  };

  return function Wrapper({ children }: { children: ReactNode }) {
    return (
      <QueryClientProvider client={queryClient}>
        <ToastProvider>
          <AuthContext.Provider value={authValue}>{children}</AuthContext.Provider>
        </ToastProvider>
      </QueryClientProvider>
    );
  };
}

describe('useToggleFavourite optimistic updates', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('optimistically adds carId to ids cache immediately and rolls back on failure', async () => {
    const queryClient = new QueryClient({
      defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
    });
    const carId = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa';
    queryClient.setQueryData<string[]>(FAVOURITES_QUERY_KEYS.ids(), []);

    let rejectRequest!: (reason?: unknown) => void;
    vi.spyOn(favouritesApi, 'add').mockImplementation(
      () =>
        new Promise<void>((_resolve, reject) => {
          rejectRequest = reject;
        }),
    );

    const { result } = renderHook(() => useToggleFavourite(), {
      wrapper: createWrapper(queryClient),
    });

    act(() => {
      result.current.mutate({ carId, isCurrentlyFavourite: false });
    });

    // Immediately added to cache before server responds
    await waitFor(() => {
      expect(queryClient.getQueryData<string[]>(FAVOURITES_QUERY_KEYS.ids())).toEqual([carId]);
    });

    // Rejecting rolls back cleanly to empty array
    act(() => {
      rejectRequest(new Error('Network error'));
    });

    await waitFor(() => {
      expect(queryClient.getQueryData<string[]>(FAVOURITES_QUERY_KEYS.ids())).toEqual([]);
    });
  });

  it('optimistically removes carId from ids cache immediately', async () => {
    const queryClient = new QueryClient({
      defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
    });
    const carId = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb';
    queryClient.setQueryData<string[]>(FAVOURITES_QUERY_KEYS.ids(), [carId]);

    vi.spyOn(favouritesApi, 'remove').mockResolvedValue(undefined);
    vi.spyOn(favouritesApi, 'getIds').mockResolvedValue([]);

    const { result } = renderHook(() => useToggleFavourite(), {
      wrapper: createWrapper(queryClient),
    });

    act(() => {
      result.current.mutate({ carId, isCurrentlyFavourite: true });
    });

    await waitFor(() => {
      expect(queryClient.getQueryData<string[]>(FAVOURITES_QUERY_KEYS.ids())).toEqual([]);
    });
  });
});
