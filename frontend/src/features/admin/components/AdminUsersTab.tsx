import { useState } from 'react';
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Shield, Users } from 'lucide-react';
import { getErrorMessage } from '@/shared/api/errors';
import { ROLE_TYPE, type RoleTypeValue } from '@/shared/config/carConstants';
import { formatPhoneDisplay } from '@/shared/lib/formatters';
import {
  Badge,
  Button,
  Card,
  Checkbox,
  EmptyState,
  Modal,
  Pagination,
  Skeleton,
  useToast,
} from '@/shared/ui';
import { useAuth } from '@/features/auth/hooks/AuthContext';
import type { UserProfile } from '@/features/auth/types/authTypes';
import { adminApi } from '@/features/admin/api/adminApi';

export function AdminUsersTab() {
  const [page, setPage] = useState(1);
  const [editingUser, setEditingUser] = useState<UserProfile | null>(null);
  const [hasAdminRole, setHasAdminRole] = useState(false);
  const [hasUserRole, setHasUserRole] = useState(true);

  const { user: currentUser } = useAuth();
  const queryClient = useQueryClient();
  const toast = useToast();

  const query = useQuery({
    queryKey: ['admin', 'users', page],
    queryFn: ({ signal }) => adminApi.getUsers(page, 20, signal),
    placeholderData: keepPreviousData,
  });

  const updateRolesMutation = useMutation({
    mutationFn: ({ userId, roles }: { userId: string; roles: RoleTypeValue[] }) =>
      adminApi.updateUserRoles(userId, roles),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['admin', 'users'] });
      toast.success('Роли пользователя обновлены');
      setEditingUser(null);
    },
    onError: (err) => toast.error('Не удалось изменить роли', getErrorMessage(err)),
  });

  function openRolesModal(target: UserProfile) {
    setEditingUser(target);
    setHasAdminRole(target.roles.some((r) => r.toLowerCase() === 'admin'));
    setHasUserRole(target.roles.some((r) => r.toLowerCase() === 'user'));
  }

  function handleSaveRoles() {
    if (!editingUser) return;
    const roles: RoleTypeValue[] = [];
    if (hasAdminRole) roles.push(ROLE_TYPE.Admin);
    if (hasUserRole) roles.push(ROLE_TYPE.User);
    if (roles.length === 0) {
      toast.error('Выберите хотя бы одну роль');
      return;
    }
    updateRolesMutation.mutate({ userId: editingUser.id, roles });
  }

  if (query.isPending) {
    return (
      <div className="space-y-3">
        {Array.from({ length: 5 }).map((_, idx) => (
          <Skeleton key={idx} className="h-16 w-full rounded-xl" />
        ))}
      </div>
    );
  }

  const users = query.data?.items ?? [];

  if (users.length === 0) {
    return (
      <EmptyState
        icon={<Users className="h-7 w-7" />}
        title="Пользователи не найдены"
      />
    );
  }

  return (
    <div className="space-y-4">
      <Card className="overflow-hidden">
        <div className="overflow-x-auto">
          <table className="w-full text-left text-sm">
            <thead className="border-b border-white/10 bg-obsidian-950/70 text-xs text-zinc-400 uppercase">
              <tr>
                <th className="px-4 py-3">Пользователь</th>
                <th className="px-4 py-3">Телефон</th>
                <th className="px-4 py-3">Роли</th>
                <th className="px-4 py-3 text-right">Действия</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-white/8">
              {users.map((item) => {
                const isSelf = item.id === currentUser?.id;
                return (
                  <tr key={item.id} className="transition-colors hover:bg-white/[0.02]">
                    <td className="px-4 py-3 font-semibold text-white">
                      {item.name} {item.surname}{' '}
                      {isSelf && <span className="text-xs text-gold-400">(вы)</span>}
                    </td>
                    <td className="px-4 py-3 font-mono text-zinc-300">
                      {formatPhoneDisplay(item.phoneNumber)}
                    </td>
                    <td className="px-4 py-3">
                      <div className="flex flex-wrap gap-1.5">
                        {item.roles.map((role) => (
                          <Badge
                            key={role}
                            variant={role.toLowerCase() === 'admin' ? 'gold' : 'default'}
                          >
                            {role}
                          </Badge>
                        ))}
                      </div>
                    </td>
                    <td className="px-4 py-3 text-right">
                      <Button
                        variant="secondary"
                        size="sm"
                        leftIcon={<Shield className="h-3.5 w-3.5 text-gold-400" />}
                        onClick={() => openRolesModal(item)}
                      >
                        Роли
                      </Button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </Card>

      {query.data && (
        <Pagination
          page={query.data.page}
          totalPages={query.data.totalPages}
          onPageChange={setPage}
        />
      )}

      <Modal
        open={Boolean(editingUser)}
        onClose={() => setEditingUser(null)}
        title="Настройка ролей"
        description={
          editingUser ? `${editingUser.name} ${editingUser.surname} (${editingUser.phoneNumber})` : ''
        }
        size="sm"
      >
        <div className="space-y-3">
          <Checkbox
            label="User"
            description="Может создавать и редактировать свои объявления, пользоваться избранным"
            checked={hasUserRole}
            onChange={(e) => setHasUserRole(e.target.checked)}
          />
          <Checkbox
            label="Admin"
            description="Полный доступ к модерации, справочникам и управлению пользователями"
            disabled={editingUser?.id === currentUser?.id}
            checked={hasAdminRole}
            onChange={(e) => setHasAdminRole(e.target.checked)}
          />
        </div>

        <div className="mt-6 flex justify-end gap-2">
          <Button variant="secondary" onClick={() => setEditingUser(null)}>
            Отмена
          </Button>
          <Button
            variant="gold"
            isLoading={updateRolesMutation.isPending}
            onClick={handleSaveRoles}
          >
            Сохранить
          </Button>
        </div>
      </Modal>
    </div>
  );
}
