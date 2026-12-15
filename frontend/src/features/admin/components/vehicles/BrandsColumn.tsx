import { useState, type FormEvent } from 'react';
import { Edit3, Plus, Trash2 } from 'lucide-react';
import { MAX_LOGO_SIZE_BYTES } from '@/shared/config/carConstants';
import { cn } from '@/shared/lib/cn';
import { Button, Card, ConfirmDialog, Input, Modal } from '@/shared/ui';
import { AdminImageInput } from '@/features/admin/components/AdminImageInput';
import { useAdminCatalogMutations } from '@/features/admin/hooks/useAdminCatalogMutations';
import { useBrands } from '@/features/catalog/hooks/useCatalogQueries';
import type { Brand } from '@/features/catalog/types/catalogTypes';

export interface BrandsColumnProps {
  selectedBrandId: string;
  onSelectBrand: (brandId: string) => void;
}

export function BrandsColumn({ selectedBrandId, onSelectBrand }: BrandsColumnProps) {
  const brandsQuery = useBrands();
  const { createBrand, updateBrand, deleteBrand } = useAdminCatalogMutations();

  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<Brand | null>(null);
  const [name, setName] = useState('');
  const [file, setFile] = useState<File | null>(null);
  const [fileError, setFileError] = useState<string | null>(null);
  const [deleting, setDeleting] = useState<Brand | null>(null);

  function openCreate() {
    setEditing(null);
    setName('');
    setFile(null);
    setFileError(null);
    setModalOpen(true);
  }

  function openEdit(brand: Brand) {
    setEditing(brand);
    setName(brand.name);
    setFile(null);
    setFileError(null);
    setModalOpen(true);
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    const trimmed = name.trim();
    if (!trimmed) return;

    if (!editing && !file) {
      setFileError('Выберите логотип для новой марки.');
      return;
    }

    if (editing) {
      await updateBrand.mutateAsync({ id: editing.id, name: trimmed, image: file });
    } else if (file) {
      await createBrand.mutateAsync({ name: trimmed, image: file });
    }
    setModalOpen(false);
  }

  async function handleConfirmDelete() {
    if (!deleting) return;
    await deleteBrand.mutateAsync(deleting.id);
    if (selectedBrandId === deleting.id) {
      onSelectBrand('');
    }
    setDeleting(null);
  }

  return (
    <>
      <Card className="flex flex-col p-5">
        <div className="mb-4 flex items-center justify-between gap-2">
          <h3 className="font-bold text-gold-300">1. Марки ({brandsQuery.data?.length ?? 0})</h3>
          <Button
            type="button"
            size="sm"
            leftIcon={<Plus className="h-3.5 w-3.5" />}
            onClick={openCreate}
          >
            Добавить
          </Button>
        </div>

        <div className="max-h-[480px] space-y-2 overflow-y-auto pr-1">
          {(brandsQuery.data ?? []).map((brand) => {
            const active = brand.id === selectedBrandId;
            return (
              <div
                key={brand.id}
                role="button"
                tabIndex={0}
                aria-pressed={active}
                onClick={() => onSelectBrand(brand.id)}
                onKeyDown={(e) => {
                  if (e.key === 'Enter' || e.key === ' ') {
                    e.preventDefault();
                    onSelectBrand(brand.id);
                  }
                }}
                className={cn(
                  'flex cursor-pointer items-center justify-between gap-2 rounded-xl border px-3 py-2.5 transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ember-500/70',
                  active
                    ? 'border-ember-500/70 bg-ember-500/15'
                    : 'border-white/8 bg-obsidian-900/70 hover:border-gold-400/35',
                )}
              >
                <div className="flex min-w-0 items-center gap-2.5">
                  {brand.imageUrl && (
                    <img
                      src={brand.imageUrl}
                      alt={brand.name}
                      className="h-7 w-7 rounded-md bg-white/5 object-contain p-0.5"
                    />
                  )}
                  <span className="truncate text-sm font-semibold text-white">{brand.name}</span>
                </div>
                <div className="flex shrink-0 gap-1" onClick={(e) => e.stopPropagation()}>
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    className="h-8 w-8"
                    aria-label={`Редактировать ${brand.name}`}
                    onClick={() => openEdit(brand)}
                  >
                    <Edit3 className="h-3.5 w-3.5" />
                  </Button>
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    className="h-8 w-8 text-red-400 hover:text-red-300"
                    aria-label={`Удалить ${brand.name}`}
                    onClick={() => setDeleting(brand)}
                  >
                    <Trash2 className="h-3.5 w-3.5" />
                  </Button>
                </div>
              </div>
            );
          })}
        </div>
      </Card>

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Редактировать марку' : 'Новая марка'}
        size="sm"
      >
        <form onSubmit={handleSubmit} className="space-y-4">
          <Input
            label="Название марки *"
            value={name}
            onChange={(e) => setName(e.target.value)}
            required
          />
          <AdminImageInput
            label="Логотип"
            file={file}
            existingImageUrl={editing?.imageUrl}
            required={!editing}
            maxSizeBytes={MAX_LOGO_SIZE_BYTES}
            error={fileError}
            onChange={(nextFile) => {
              setFile(nextFile);
              if (nextFile) setFileError(null);
            }}
          />
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="secondary" onClick={() => setModalOpen(false)}>
              Отмена
            </Button>
            <Button type="submit" isLoading={createBrand.isPending || updateBrand.isPending}>
              Сохранить
            </Button>
          </div>
        </form>
      </Modal>

      <ConfirmDialog
        open={Boolean(deleting)}
        onClose={() => setDeleting(null)}
        onConfirm={handleConfirmDelete}
        title="Удалить марку?"
        description={deleting ? `Марка «${deleting.name}» будет удалена.` : ''}
        confirmLabel="Удалить"
        isLoading={deleteBrand.isPending}
      />
    </>
  );
}
