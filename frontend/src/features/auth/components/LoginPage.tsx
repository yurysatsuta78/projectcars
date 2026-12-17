import { useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { motion } from 'motion/react';
import { KeyRound, LogIn, Phone } from 'lucide-react';
import { getErrorMessage } from '@/shared/api/errors';
import { Button, Card, Input, useToast } from '@/shared/ui';
import { useAuth } from '@/features/auth/hooks/AuthContext';
import { loginFormSchema, type LoginFormValues } from '@/features/auth/types/authTypes';

interface LocationState {
  from?: string;
}

export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const toast = useToast();
  const [serverError, setServerError] = useState<string | null>(null);

  const redirectTo = (location.state as LocationState | null)?.from ?? '/';

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<LoginFormValues>({
    resolver: zodResolver(loginFormSchema),
    defaultValues: { phoneNumber: '', password: '' },
  });

  async function onSubmit(values: LoginFormValues) {
    setServerError(null);
    try {
      const user = await login(values);
      toast.success(`Добро пожаловать, ${user.name}!`);
      navigate(redirectTo, { replace: true });
    } catch (err) {
      setServerError(getErrorMessage(err, 'Неверный номер телефона или пароль.'));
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
            <div className="mx-auto mb-3 flex h-12 w-12 items-center justify-center rounded-2xl border border-ember-500/35 bg-ember-500/15 text-gold-400">
              <LogIn className="h-6 w-6" />
            </div>
            <h1 className="text-2xl font-extrabold text-white">Вход в аккаунт</h1>
            <p className="mt-1.5 text-sm text-zinc-400">
              Управляйте объявлениями и сохраняйте авто в избранное
            </p>
          </div>

          {serverError && (
            <div className="mb-5 rounded-xl border border-red-500/35 bg-red-500/10 px-4 py-3 text-sm text-red-300">
              {serverError}
            </div>
          )}

          <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" noValidate>
            <Input
              label="Номер телефона"
              type="tel"
              placeholder="+375291234567"
              autoComplete="tel"
              leftIcon={<Phone className="h-4 w-4" />}
              error={errors.phoneNumber?.message}
              {...register('phoneNumber')}
            />

            <Input
              label="Пароль"
              type="password"
              placeholder="Введите пароль"
              autoComplete="current-password"
              leftIcon={<KeyRound className="h-4 w-4" />}
              error={errors.password?.message}
              {...register('password')}
            />

            <Button type="submit" size="lg" className="mt-2 w-full" isLoading={isSubmitting}>
              Войти
            </Button>
          </form>

          <p className="mt-6 text-center text-sm text-zinc-400">
            Ещё нет аккаунта?{' '}
            <Link
              to="/register"
              state={location.state}
              className="font-semibold text-gold-400 transition-colors hover:text-ember-400"
            >
              Зарегистрироваться
            </Link>
          </p>
        </Card>
      </motion.div>
    </div>
  );
}
