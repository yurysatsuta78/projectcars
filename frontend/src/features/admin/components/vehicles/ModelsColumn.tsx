import { useState, type FormEvent } from 'react';
import { Edit3, Plus, Trash2 } from 'lucide-react';
import { cn } from '@/shared/lib/cn';
import { Button, Card, ConfirmDialog, Input, Modal } from '@/shared/ui';
import { useAdminCatalogMutations } from '@/features/admin/hooks/useAdminCatalogMutations';
import { useModels } from '@/features/catalog/hooks/useCatalogQueries';
import type { CarModel } from '@/features/catalog/types/catalogTypes';

export interface ModelsColumnProps {
  brandId: string;
  selectedModelId: string;
  onSelectModel: (modelId: string) => void;
}

export function ModelsColumn({ brandId, selectedModelId, onSelectModel }: ModelsColumnProps) {
  const modelsQuery = useModels(brandId || undefined, Boolean(brandId));
  const { createModel, updateModel, deleteModel } = useAdminCatalogMutations();

  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<CarModel | null>(null);
  const [name, setName] = useState('');
  const [deleting, setDeleting] = useState<CarModel | null>(null);

  function openCreate() {
    setEditing(null);
    setName('');
    setModalOpen(true);
  }

  function openEdit(model: CarModel) {
    setEditing(model);
    setName(model.name);
    setModalOpen(true);
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    const trimmed = name.trim();
    if (!trimmed) return;

    if (editing) {
      await updateModel.mutateAsync({ id: editing.id, name: trimmed });
    } else {
      await createModel.mutateAsync({ name: trimmed, brandId });
    }
    setModalOpen(false);
  }

  async function handleConfirmDelete() {
    if (!deleting) return;
    await deleteModel.mutateAsync(deleting.id);
    if (selectedModelId === deleting.id) {
      onSelectModel('');
    }
    setDeleting(null);
  }

  return (
    <>
      <Card className="flex flex-col p-5">
        <div className="mb-4 flex items-center justify-between gap-2">
          <h3 className="font-bold text-gold-300">2. Модели</h3>
          <Button
            type="button"
            size="sm"
            disabled={!brandId}
            leftIcon={<Plus className="h-3.5 w-3.5" />}
            onClick={openCreate}
          >
            Добавить
          </Button>
        </div>

        {!brandId ? (
          <p className="py-12 text-center text-sm text-zinc-500">Выберите марку слева</p>
        ) : (
          <div className="max-h-[480px] space-y-2 overflow-y-auto pr-1">
            {(modelsQuery.data ?? []).map((model) => {
              const active = model.id === selectedModelId;
              return (
                <div
                  key={model.id}
                  role="button"
                  tabIndex={0}
                  aria-pressed={active}
                  onClick={() => onSelectModel(model.id)}
                  onKeyDown={(e) => {
                    if (e.key === 'Enter' || e.key === ' ') {
                      e.preventDefault();
                      onSelectModel(model.id);
                    }
                  }}
                  className={cn(
                    'flex cursor-pointer items-center justify-between gap-2 rounded-xl border px-3 py-2.5 transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ember-500/70',
                    active
                      ? 'border-ember-500/70 bg-ember-500/15'
                      : 'border-white/8 bg-obsidian-900/70 hover:border-gold-400/35',
                  )}
                >
                  <span className="truncate text-sm font-semibold text-white">{model.name}</span>
                  <div className="flex shrink-0 gap-1" onClick={(e) => e.stopPropagation()}>
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon"
                      className="h-8 w-8"
                      aria-label={`Редактировать ${model.name}`}
                      onClick={() => openEdit(model)}
                    >
                      <Edit3 className="h-3.5 w-3.5" />
                    </Button>
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon"
                      className="h-8 w-8 text-red-400"
                      aria-label={`Удалить ${model.name}`}
                      onClick={() => setDeleting(model)}
                    >
                      <Trash2 className="h-3.5 w-3.5" />
                    </Button>
                  </div>
                </div>
              );
            })}
            {(modelsQuery.data?.length ?? 0) === 0 && (
              <p className="py-8 text-center text-sm text-zinc-500">Моделей пока нет</p>
            )}
          </div>
        )}
      </Card>

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Редактировать модель' : 'Новая модель'}
        size="sm"
      >
        <form onSubmit={handleSubmit} className="space-y-4">
          <Input
            label="Название модели *"
            value={name}
            onChange={(e) => setName(e.target.value)}
            required
          />
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="secondary" onClick={() => setModalOpen(false)}>
              Отмена
            </Button>
            <Button type="submit" isLoading={createModel.isPending || updateModel.isPending}>
              Сохранить
            </Button>
          </div>
        </form>
      </Modal>

      <ConfirmDialog
        open={Boolean(deleting)}
        onClose={() => setDeleting(null)}
        onConfirm={handleConfirmDelete}
        title="Удалить модель?"
        description={deleting ? `Модель «${deleting.name}» будет удалена.` : ''}
        confirmLabel="Удалить"
        isLoading={deleteModel.isPending}
      />
    </>
  );
}
