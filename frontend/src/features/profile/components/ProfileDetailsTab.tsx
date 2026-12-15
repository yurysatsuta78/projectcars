import { useMemo } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation } from '@tanstack/react-query';
import { Phone, Save, User } from 'lucide-react';
import { getErrorMessage } from '@/shared/api/errors';
import { Button, Card, Input, useToast } from '@/shared/ui';
import { useAuth } from '@/features/auth/hooks/AuthContext';
import { profileApi } from '@/features/profile/api/profileApi';
import {
  updateProfileSchema,
  type UpdateProfileFormValues,
} from '@/features/profile/types/profileTypes';

export function ProfileDetailsTab() {
  const { user, setUser } = useAuth();
  const toast = useToast();

  const formValues = useMemo<UpdateProfileFormValues>(
    () => ({
      name: user?.name ?? '',
      surname: user?.surname ?? '',
      phoneNumber: user?.phoneNumber ?? '',
    }),
    [user],
  );

  const {
    register,
    handleSubmit,
    formState: { errors, isDirty },
  } = useForm<UpdateProfileFormValues>({
    resolver: zodResolver(updateProfileSchema),
    values: formValues,
  });

  const mutation = useMutation({
    mutationFn: (values: UpdateProfileFormValues) => profileApi.updateProfile(values),
    onSuccess: (updated) => {
      setUser(updated);
      toast.success('Профиль обновлён');
    },
    onError: (err) => toast.error('Не удалось обновить профиль', getErrorMessage(err)),
  });

  return (
    <Card className="max-w-xl p-6">
      <h2 className="text-lg font-bold text-white">Личные данные</h2>
      <p className="mt-1 text-sm text-zinc-400">
        Эти данные отображаются покупателям в ваших объявлениях
      </p>

      <form
        onSubmit={handleSubmit((values) => mutation.mutate(values))}
        className="mt-5 space-y-4"
        noValidate
      >
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <Input
            label="Имя"
            leftIcon={<User className="h-4 w-4" />}
            error={errors.name?.message}
            {...register('name')}
          />
          <Input
            label="Фамилия"
            error={errors.surname?.message}
            {...register('surname')}
          />
        </div>

        <Input
          label="Номер телефона"
          type="tel"
          leftIcon={<Phone className="h-4 w-4" />}
          hint="Используется для входа и связи с покупателями"
          error={errors.phoneNumber?.message}
          {...register('phoneNumber')}
        />

        <div className="pt-2">
          <Button
            type="submit"
            disabled={!isDirty}
            isLoading={mutation.isPending}
            leftIcon={<Save className="h-4 w-4" />}
          >
            Сохранить профиль
          </Button>
        </div>
      </form>
    </Card>
  );
}
