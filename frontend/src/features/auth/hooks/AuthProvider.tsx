import { useCallback, useEffect, type ReactNode } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { isApiError } from '@/shared/api/errors';
import { setOnAuthFailure } from '@/shared/api/httpClient';
import { authApi } from '@/features/auth/api/authApi';
import {
  AUTH_ME_QUERY_KEY,
  AuthContext,
  type AuthContextValue,
} from '@/features/auth/hooks/authContextValue';
import type {
  LoginFormValues,
  RegisterPayload,
  UserProfile,
} from '@/features/auth/types/authTypes';

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient();

  const meQuery = useQuery<UserProfile | null>({
    queryKey: AUTH_ME_QUERY_KEY,
    queryFn: async ({ signal }) => {
      try {
        return await authApi.getCurrentUser(signal);
      } catch (err) {
        if (isApiError(err) && err.status === 401) {
          return null;
        }
        throw err;
      }
    },
    retry: false,
    staleTime: 5 * 60 * 1000,
  });

  useEffect(() => {
    setOnAuthFailure(() => {
      queryClient.setQueryData<UserProfile | null>(AUTH_ME_QUERY_KEY, null);
    });
    return () => setOnAuthFailure(null);
  }, [queryClient]);

  const loginMutation = useMutation({
    mutationFn: (payload: LoginFormValues) => authApi.login(payload),
    onSuccess: (response) => {
      queryClient.setQueryData<UserProfile | null>(AUTH_ME_QUERY_KEY, response.user);
      void queryClient.invalidateQueries({ queryKey: ['favourites'] });
    },
  });

  const registerMutation = useMutation({
    mutationFn: async (payload: RegisterPayload) => {
      await authApi.register(payload);
      const auth = await authApi.login({
        phoneNumber: payload.phoneNumber,
        password: payload.password,
      });
      return auth.user;
    },
    onSuccess: (user) => {
      queryClient.setQueryData<UserProfile | null>(AUTH_ME_QUERY_KEY, user);
    },
  });

  const logoutMutation = useMutation({
    mutationFn: () => authApi.logout(),
    onSettled: () => {
      queryClient.setQueryData<UserProfile | null>(AUTH_ME_QUERY_KEY, null);
      queryClient.removeQueries({ queryKey: ['favourites'] });
      queryClient.removeQueries({ queryKey: ['my-cars'] });
      queryClient.removeQueries({ queryKey: ['admin'] });
    },
  });

  const setUser = useCallback(
    (nextUser: UserProfile | null) => {
      queryClient.setQueryData<UserProfile | null>(AUTH_ME_QUERY_KEY, nextUser);
    },
    [queryClient],
  );

  const user = meQuery.data ?? null;
  const isAdmin = Boolean(user?.roles.some((r) => r.toLowerCase() === 'admin'));

  const value: AuthContextValue = {
    user,
    isLoading: meQuery.isPending,
    isAuthenticated: user !== null,
    isAdmin,
    login: async (payload) => {
      const response = await loginMutation.mutateAsync(payload);
      return response.user;
    },
    register: (payload) => registerMutation.mutateAsync(payload),
    logout: async () => {
      await logoutMutation.mutateAsync();
    },
    setUser,
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
