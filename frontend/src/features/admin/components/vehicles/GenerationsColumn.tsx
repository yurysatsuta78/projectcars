import { useState, type FormEvent } from 'react';
import { Edit3, Plus, Trash2 } from 'lucide-react';
import { MAX_CAR_YEAR, MIN_CAR_YEAR } from '@/shared/config/carConstants';
import { Badge, Button, Card, Checkbox, ConfirmDialog, Input, Modal } from '@/shared/ui';
import { AdminImageInput } from '@/features/admin/components/AdminImageInput';
import { useAdminCatalogMutations } from '@/features/admin/hooks/useAdminCatalogMutations';
import { useGenerations } from '@/features/catalog/hooks/useCatalogQueries';
import type { Generation } from '@/features/catalog/types/catalogTypes';

export interface GenerationsColumnProps {
  modelId: string;
}

export function GenerationsColumn({ modelId }: GenerationsColumnProps) {
  const generationsQuery = useGenerations(modelId || undefined, Boolean(modelId));
  const { createGeneration, updateGeneration, deleteGeneration } = useAdminCatalogMutations();

  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<Generation | null>(null);
  const [name, setName] = useState('');
  const [restyling, setRestyling] = useState(false);
  const [startYear, setStartYear] = useState('2018');
  const [endYear, setEndYear] = useState('2025');
  const [yearError, setYearError] = useState<string | null>(null);
  const [file, setFile] = useState<File | null>(null);
  const [fileError, setFileError] = useState<string | null>(null);
  const [deleting, setDeleting] = useState<Generation | null>(null);

  function openCreate() {
    setEditing(null);
    setName('');
    setRestyling(false);
    setStartYear('2018');
    setEndYear('2025');
    setYearError(null);
    setFile(null);
    setFileError(null);
    setModalOpen(true);
  }

  function openEdit(gen: Generation) {
    setEditing(gen);
    setName(gen.name);
    setRestyling(gen.restyling);
    setStartYear(String(gen.startYear));
    setEndYear(String(gen.endYear));
    setYearError(null);
    setFile(null);
    setFileError(null);
    setModalOpen(true);
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    const trimmed = name.trim();
    if (!trimmed) return;

    const start = Number(startYear);
    const end = Number(endYear);
    const maxAllowedYear = MAX_CAR_YEAR;

    if (!Number.isInteger(start) || !Number.isInteger(end) || start < MIN_CAR_YEAR || end > maxAllowedYear) {
      setYearError(`Годы должны быть целыми числами в диапазоне ${MIN_CAR_YEAR}–${maxAllowedYear}.`);
      return;
    }

    if (start > end) {
      setYearError('Год начала не может быть больше года окончания.');
      return;
    }

    setYearError(null);

    if (!editing && !file) {
      setFileError('Выберите изображение для нового поколения.');
      return;
    }

    if (editing) {
      await updateGeneration.mutateAsync({
        id: editing.id,
        name: trimmed,
        restyling,
        startYear: start,
        endYear: end,
        image: file,
      });
    } else if (file) {
      await createGeneration.mutateAsync({
        name: trimmed,
        restyling,
        startYear: start,
        endYear: end,
        modelId,
        image: file,
      });
    }
    setModalOpen(false);
  }

  async function handleConfirmDelete() {
    if (!deleting) return;
    await deleteGeneration.mutateAsync(deleting.id);
    setDeleting(null);
  }

  return (
    <>
      <Card className="flex flex-col p-5">
        <div className="mb-4 flex items-center justify-between gap-2">
          <h3 className="font-bold text-gold-300">3. Поколения</h3>
          <Button
            type="button"
            size="sm"
            disabled={!modelId}
            leftIcon={<Plus className="h-3.5 w-3.5" />}
            onClick={openCreate}
          >
            Добавить
          </Button>
        </div>

        {!modelId ? (
          <p className="py-12 text-center text-sm text-zinc-500">Выберите модель посередине</p>
        ) : (
          <div className="max-h-[480px] space-y-2 overflow-y-auto pr-1">
            {(generationsQuery.data ?? []).map((gen) => (
              <div
                key={gen.id}
                className="flex items-center justify-between gap-2 rounded-xl border border-white/8 bg-obsidian-900/70 px-3 py-2.5"
              >
                <div className="min-w-0">
                  <div className="flex items-center gap-1.5">
                    <span className="truncate text-sm font-semibold text-white">{gen.name}</span>
                    {gen.restyling && <Badge variant="orange">Рест.</Badge>}
                  </div>
                  <p className="font-mono text-xs text-zinc-400">
                    {gen.startYear}–{gen.endYear}
                  </p>
                </div>
                <div className="flex shrink-0 gap-1">
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    className="h-8 w-8"
                    aria-label={`Редактировать ${gen.name}`}
                    onClick={() => openEdit(gen)}
                  >
                    <Edit3 className="h-3.5 w-3.5" />
                  </Button>
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    className="h-8 w-8 text-red-400"
                    aria-label={`Удалить ${gen.name}`}
                    onClick={() => setDeleting(gen)}
                  >
                    <Trash2 className="h-3.5 w-3.5" />
                  </Button>
                </div>
              </div>
            ))}
            {(generationsQuery.data?.length ?? 0) === 0 && (
              <p className="py-8 text-center text-sm text-zinc-500">Поколений пока нет</p>
            )}
          </div>
        )}
      </Card>

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editing ? 'Редактировать поколение' : 'Новое поколение'}
        size="sm"
      >
        <form onSubmit={handleSubmit} className="space-y-4">
          <Input
            label="Название поколения *"
            placeholder="G20"
            value={name}
            onChange={(e) => setName(e.target.value)}
            required
          />
          <div className="space-y-1.5">
            <div className="grid grid-cols-2 gap-3">
              <Input
                label="Год начала *"
                type="number"
                min={MIN_CAR_YEAR}
                max={MAX_CAR_YEAR}
                value={startYear}
                onChange={(e) => {
                  setStartYear(e.target.value);
                  if (yearError) setYearError(null);
                }}
                required
              />
              <Input
                label="Год конца *"
                type="number"
                min={MIN_CAR_YEAR}
                max={MAX_CAR_YEAR}
                value={endYear}
                onChange={(e) => {
                  setEndYear(e.target.value);
                  if (yearError) setYearError(null);
                }}
                required
              />
            </div>
            {yearError && <p className="text-xs text-red-400">{yearError}</p>}
          </div>
          <Checkbox
            label="Рестайлинг"
            checked={restyling}
            onChange={(e) => setRestyling(e.target.checked)}
          />
          <AdminImageInput
            label="Изображение поколения"
            file={file}
            existingImageUrl={editing?.imageUrl}
            required={!editing}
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
            <Button
              type="submit"
              isLoading={createGeneration.isPending || updateGeneration.isPending}
            >
              Сохранить
            </Button>
          </div>
        </form>
      </Modal>

      <ConfirmDialog
        open={Boolean(deleting)}
        onClose={() => setDeleting(null)}
        onConfirm={handleConfirmDelete}
        title="Удалить поколение?"
        description={deleting ? `Поколение «${deleting.name}» будет удалено.` : ''}
        confirmLabel="Удалить"
        isLoading={deleteGeneration.isPending}
      />
    </>
  );
}
