import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { CheckCircle2, Edit3, Eye, EyeOff, Trash2 } from 'lucide-react';
import { CAR_STATUS, type CarStatusValue } from '@/shared/config/carConstants';
import { Button, Card, ConfirmDialog } from '@/shared/ui';
import { useCarStatusActions } from '@/features/listings/hooks/useCarMutations';

export interface CarManageActionsProps {
  carId: string;
  status: CarStatusValue;
}

export function CarManageActions({ carId, status }: CarManageActionsProps) {
  const navigate = useNavigate();
  const [deleteDialogOpen, setDeleteDialogOpen] = useState(false);
  const { hideMutation, unhideMutation, markSoldMutation, deleteMutation } = useCarStatusActions();

  async function handleConfirmDelete() {
    await deleteMutation.mutateAsync(carId);
    setDeleteDialogOpen(false);
    navigate('/profile');
  }

  return (
    <>
      <Card className="border-ember-500/25 p-5">
        <p className="mb-3 text-xs font-bold tracking-wider text-ember-400 uppercase">
          Управление объявлением
        </p>
        <div className="grid grid-cols-1 gap-2">
          <Link to={`/cars/${carId}/edit`}>
            <Button
              type="button"
              variant="secondary"
              className="w-full justify-start"
              leftIcon={<Edit3 className="h-4 w-4 text-gold-400" />}
            >
              Редактировать и фото
            </Button>
          </Link>

          {status === CAR_STATUS.Active ? (
            <Button
              type="button"
              variant="secondary"
              className="w-full justify-start"
              leftIcon={<EyeOff className="h-4 w-4 text-zinc-400" />}
              isLoading={hideMutation.isPending}
              onClick={() => hideMutation.mutate(carId)}
            >
              Скрыть объявление
            </Button>
          ) : (
            <Button
              type="button"
              variant="secondary"
              className="w-full justify-start"
              leftIcon={<Eye className="h-4 w-4 text-emerald-400" />}
              isLoading={unhideMutation.isPending}
              onClick={() => unhideMutation.mutate(carId)}
            >
              Вернуть в активные
            </Button>
          )}

          {status !== CAR_STATUS.Sold && (
            <Button
              type="button"
              variant="secondary"
              className="w-full justify-start"
              leftIcon={<CheckCircle2 className="h-4 w-4 text-gold-400" />}
              isLoading={markSoldMutation.isPending}
              onClick={() => markSoldMutation.mutate(carId)}
            >
              Отметить как продано
            </Button>
          )}

          <Button
            type="button"
            variant="danger"
            className="w-full justify-start"
            leftIcon={<Trash2 className="h-4 w-4" />}
            onClick={() => setDeleteDialogOpen(true)}
          >
            Удалить объявление
          </Button>
        </div>
      </Card>

      <ConfirmDialog
        open={deleteDialogOpen}
        onClose={() => setDeleteDialogOpen(false)}
        onConfirm={handleConfirmDelete}
        title="Удалить объявление?"
        description="Объявление и все его фотографии будут удалены без возможности восстановления."
        confirmLabel="Удалить"
        isLoading={deleteMutation.isPending}
      />
    </>
  );
}
