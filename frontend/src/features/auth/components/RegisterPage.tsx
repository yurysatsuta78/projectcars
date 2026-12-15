import { useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { motion } from 'motion/react';
import { KeyRound, Phone, User, UserPlus } from 'lucide-react';
import { getErrorMessage } from '@/shared/api/errors';
import { Button, Card, Input, useToast } from '@/shared/ui';
import { useAuth } from '@/features/auth/hooks/AuthContext';
import { registerFormSchema, type RegisterFormValues } from '@/features/auth/types/authTypes';

interface LocationState {
  from?: string;
}

export function RegisterPage() {
  const { register: registerAccount } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const toast = useToast();
  const [serverError, setServerError] = useState<string | null>(null);

  const redirectTo = (location.state as LocationState | null)?.from ?? '/';

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<RegisterFormValues>({
    resolver: zodResolver(registerFormSchema),
    defaultValues: {
      name: '',
      surname: '',
      phoneNumber: '',
      password: '',
      confirmPassword: '',
    },
  });

  async function onSubmit(values: RegisterFormValues) {
    setServerError(null);
    try {
      const user = await registerAccount({
        name: values.name,
        surname: values.surname,
        phoneNumber: values.phoneNumber,
        password: values.password,
      });
      toast.success(`Аккаунт создан! Добро пожаловать, ${user.name}.`);
      navigate(redirectTo, { replace: true });
    } catch (err) {
      setServerError(getErrorMessage(err, 'Не удалось завершить регистрацию.'));
    }
  }

  return (
    <div className="flex min-h-[calc(100vh-14rem)] items-center justify-center py-10">
      <motion.div
        initial={{ opacity: 0, y: 12 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.22 }}
        className="w-full max-w-md"
      >
        <Card className="border-gold-400/20 p-7 sm:p-8">
          <div className="mb-6 text-center">
            <div className="mx-auto mb-3 flex h-12 w-12 items-center justify-center rounded-2xl border border-gold-400/35 bg-gold-400/10 text-gold-400">
              <UserPlus className="h-6 w-6" />
            </div>
            <h1 className="text-2xl font-extrabold text-white">Регистрация</h1>
            <p className="mt-1.5 text-sm text-zinc-400">
              Создайте профиль, чтобы продавать и сохранять автомобили
            </p>
          </div>

          {serverError && (
            <div className="mb-5 rounded-xl border border-red-500/35 bg-red-500/10 px-4 py-3 text-sm text-red-300">
              {serverError}
            </div>
          )}

          <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" noValidate>
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <Input
                label="Имя"
                placeholder="Алексей"
                autoComplete="given-name"
                leftIcon={<User className="h-4 w-4" />}
                error={errors.name?.message}
                {...register('name')}
              />
              <Input
                label="Фамилия"
                placeholder="Иванов"
                autoComplete="family-name"
                error={errors.surname?.message}
                {...register('surname')}
              />
            </div>

            <Input
              label="Номер телефона"
              type="tel"
              placeholder="+375291234567"
              hint="Формат: 9–15 цифр, например +375291234567"
              autoComplete="tel"
              leftIcon={<Phone className="h-4 w-4" />}
              error={errors.phoneNumber?.message}
              {...register('phoneNumber')}
            />

            <Input
              label="Пароль"
              type="password"
              placeholder="Минимум 6 символов"
              autoComplete="new-password"
              leftIcon={<KeyRound className="h-4 w-4" />}
              error={errors.password?.message}
              {...register('password')}
            />

            <Input
              label="Подтверждение пароля"
              type="password"
              placeholder="Повторите пароль"
              autoComplete="new-password"
              leftIcon={<KeyRound className="h-4 w-4" />}
              error={errors.confirmPassword?.message}
              {...register('confirmPassword')}
            />

            <Button type="submit" variant="gold" size="lg" className="mt-2 w-full" isLoading={isSubmitting}>
              Создать аккаунт
            </Button>
          </form>

          <p className="mt-6 text-center text-sm text-zinc-400">
            Уже есть аккаунт?{' '}
            <Link
              to="/login"
              state={location.state}
              className="font-semibold text-gold-400 transition-colors hover:text-ember-400"
            >
              Войти
            </Link>
          </p>
        </Card>
      </motion.div>
    </div>
  );
}
