import { useNavigate } from 'react-router-dom';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation } from '@tanstack/react-query';
import { KeyRound, ShieldCheck } from 'lucide-react';
import { getErrorMessage } from '@/shared/api/errors';
import { Button, Card, Input, useToast } from '@/shared/ui';
import { useAuth } from '@/features/auth/hooks/AuthContext';
import { profileApi } from '@/features/profile/api/profileApi';
import {
  changePasswordSchema,
  type ChangePasswordFormValues,
} from '@/features/profile/types/profileTypes';

export function ChangePasswordTab() {
  const { setUser } = useAuth();
  const navigate = useNavigate();
  const toast = useToast();

  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<ChangePasswordFormValues>({
    resolver: zodResolver(changePasswordSchema),
    defaultValues: {
      currentPassword: '',
      newPassword: '',
      confirmNewPassword: '',
    },
  });

  const mutation = useMutation({
    mutationFn: (values: ChangePasswordFormValues) =>
      profileApi.changePassword({
        currentPassword: values.currentPassword,
        newPassword: values.newPassword,
      }),
    onSuccess: () => {
      setUser(null);
      toast.success('Пароль изменён', 'Пожалуйста, войдите с новым паролем.');
      navigate('/login', { replace: true });
    },
    onError: (err) => toast.error('Не удалось сменить пароль', getErrorMessage(err)),
  });

  return (
    <Card className="max-w-xl p-6">
      <h2 className="text-lg font-bold text-white">Смена пароля</h2>
      <p className="mt-1 text-sm text-zinc-400">
        После смены пароля активная сессия будет завершена для вашей безопасности.
      </p>

      <form
        onSubmit={handleSubmit((values) => mutation.mutate(values))}
        className="mt-5 space-y-4"
        noValidate
      >
        <Input
          label="Текущий пароль"
          type="password"
          autoComplete="current-password"
          leftIcon={<KeyRound className="h-4 w-4" />}
          error={errors.currentPassword?.message}
          {...register('currentPassword')}
        />
        <Input
          label="Новый пароль"
          type="password"
          autoComplete="new-password"
          leftIcon={<KeyRound className="h-4 w-4" />}
          error={errors.newPassword?.message}
          {...register('newPassword')}
        />
        <Input
          label="Подтверждение нового пароля"
          type="password"
          autoComplete="new-password"
          leftIcon={<KeyRound className="h-4 w-4" />}
          error={errors.confirmNewPassword?.message}
          {...register('confirmNewPassword')}
        />

        <div className="pt-2">
          <Button
            type="submit"
            variant="gold"
            isLoading={mutation.isPending}
            leftIcon={<ShieldCheck className="h-4 w-4" />}
          >
            Обновить пароль
          </Button>
        </div>
      </form>
    </Card>
  );
}
