import { z } from 'zod';
import { normalizePhoneInput } from '@/shared/lib/formatters';

export const PHONE_REGEX = /^\+?[0-9]{9,15}$/;

export const userProfileSchema = z.object({
  id: z.string().uuid(),
  name: z.string(),
  surname: z.string(),
  phoneNumber: z.string(),
  roles: z.array(z.string()),
});

export type UserProfile = z.infer<typeof userProfileSchema>;

export const authResponseSchema = z.object({
  user: userProfileSchema,
  accessToken: z.string(),
});

export type AuthResponse = z.infer<typeof authResponseSchema>;

export const loginFormSchema = z.object({
  phoneNumber: z
    .string()
    .trim()
    .transform(normalizePhoneInput)
    .refine((val) => PHONE_REGEX.test(val), {
      message: 'Введите номер от 9 до 15 цифр (можно с «+»)',
    }),
  password: z.string().min(6, 'Минимум 6 символов').max(100, 'Максимум 100 символов'),
});

export type LoginFormValues = z.infer<typeof loginFormSchema>;

export const registerFormSchema = z
  .object({
    name: z.string().trim().min(1, 'Введите имя').max(50, 'Максимум 50 символов'),
    surname: z.string().trim().min(1, 'Введите фамилию').max(50, 'Максимум 50 символов'),
    phoneNumber: z
      .string()
      .trim()
      .transform(normalizePhoneInput)
      .refine((val) => PHONE_REGEX.test(val), {
        message: 'Введите номер от 9 до 15 цифр (можно с «+»)',
      }),
    password: z.string().min(6, 'Минимум 6 символов').max(100, 'Максимум 100 символов'),
    confirmPassword: z.string().min(1, 'Подтвердите пароль'),
  })
  .refine((data) => data.password === data.confirmPassword, {
    message: 'Пароли не совпадают',
    path: ['confirmPassword'],
  });

export type RegisterFormValues = z.infer<typeof registerFormSchema>;

export interface RegisterPayload {
  name: string;
  surname: string;
  phoneNumber: string;
  password: string;
}
