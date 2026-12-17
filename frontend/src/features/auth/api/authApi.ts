import { apiFetch } from '@/shared/api/httpClient';
import {
  authResponseSchema,
  userProfileSchema,
  type AuthResponse,
  type LoginFormValues,
  type RegisterPayload,
  type UserProfile,
} from '@/features/auth/types/authTypes';

export const authApi = {
  getCurrentUser: (signal?: AbortSignal) =>
    apiFetch<UserProfile>('/api/v1/users/me', {
      schema: userProfileSchema,
      signal,
    }),

  login: (payload: LoginFormValues) =>
    apiFetch<AuthResponse>('/api/v1/auth/login', {
      method: 'POST',
      body: payload,
      schema: authResponseSchema,
      skipAuthRefresh: true,
    }),

  register: (payload: RegisterPayload) =>
    apiFetch<UserProfile>('/api/v1/auth/register', {
      method: 'POST',
      body: payload,
      schema: userProfileSchema,
      skipAuthRefresh: true,
    }),

  logout: () =>
    apiFetch<void>('/api/v1/auth/logout', {
      method: 'POST',
      skipAuthRefresh: true,
    }),
};
