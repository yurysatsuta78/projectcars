import { apiFetch } from '@/shared/api/httpClient';
import { userProfileSchema, type UserProfile } from '@/features/auth/types/authTypes';
import type { UpdateProfileFormValues } from '@/features/profile/types/profileTypes';

export const profileApi = {
  updateProfile: (payload: UpdateProfileFormValues) =>
    apiFetch<UserProfile>('/api/v1/users/me', {
      method: 'PUT',
      body: payload,
      schema: userProfileSchema,
    }),

  changePassword: (payload: { currentPassword: string; newPassword: string }) =>
    apiFetch<void>('/api/v1/users/me/password', {
      method: 'PUT',
      body: payload,
    }),
};
