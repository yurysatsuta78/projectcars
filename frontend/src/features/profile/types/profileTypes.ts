import { z } from 'zod';
import { normalizePhoneInput } from '@/shared/lib/formatters';
import { PHONE_REGEX } from '@/features/auth/types/authTypes';

export const updateProfileSchema = z.object({
  name: z.string().trim().min(1, 'Введите имя').max(50, 'Максимум 50 символов'),
  surname: z.string().trim().min(1, 'Введите фамилию').max(50, 'Максимум 50 символов'),
  phoneNumber: z
    .string()
    .trim()
    .transform(normalizePhoneInput)
    .refine((val) => PHONE_REGEX.test(val), {
      message: 'Введите номер от 9 до 15 цифр (можно с «+»)',
    }),
});

export type UpdateProfileFormValues = z.infer<typeof updateProfileSchema>;

export const changePasswordSchema = z
  .object({
    currentPassword: z.string().min(1, 'Введите текущий пароль'),
    newPassword: z.string().min(6, 'Минимум 6 символов').max(100, 'Максимум 100 символов'),
    confirmNewPassword: z.string().min(1, 'Подтвердите новый пароль'),
  })
  .refine((data) => data.newPassword === data.confirmNewPassword, {
    message: 'Новые пароли не совпадают',
    path: ['confirmNewPassword'],
  });

export type ChangePasswordFormValues = z.infer<typeof changePasswordSchema>;
