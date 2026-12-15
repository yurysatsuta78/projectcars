import { useState, type FormEvent } from 'react';
import { Edit3, Plus, Trash2 } from 'lucide-react';
import { cn } from '@/shared/lib/cn';
import { Button, Card, ConfirmDialog, Input, Modal } from '@/shared/ui';
import { useAdminCatalogMutations } from '@/features/admin/hooks/useAdminCatalogMutations';
import { useCities, useRegions } from '@/features/catalog/hooks/useCatalogQueries';
import type { City, Region } from '@/features/catalog/types/catalogTypes';

type DeleteTarget =
  | { kind: 'region'; id: string; name: string }
  | { kind: 'city'; id: string; name: string };

export function AdminLocationsTab() {
  const [selectedRegionId, setSelectedRegionId] = useState('');
  const regionsQuery = useRegions();
  const citiesQuery = useCities(selectedRegionId || undefined, Boolean(selectedRegionId));
  const {
    createRegion,
    updateRegion,
    deleteRegion,
    createCity,
    updateCity,
    deleteCity,
  } = useAdminCatalogMutations();

  const [regionModalOpen, setRegionModalOpen] = useState(false);
  const [editingRegion, setEditingRegion] = useState<Region | null>(null);
  const [regionName, setRegionName] = useState('');

  const [cityModalOpen, setCityModalOpen] = useState(false);
  const [editingCity, setEditingCity] = useState<City | null>(null);
  const [cityName, setCityName] = useState('');

  const [deleteTarget, setDeleteTarget] = useState<DeleteTarget | null>(null);

  async function handleRegionSubmit(e: FormEvent) {
    e.preventDefault();
    const trimmed = regionName.trim();
    if (!trimmed) return;

    if (editingRegion) {
      await updateRegion.mutateAsync({ id: editingRegion.id, name: trimmed });
    } else {
      await createRegion.mutateAsync(trimmed);
    }
    setRegionModalOpen(false);
  }

  async function handleCitySubmit(e: FormEvent) {
    e.preventDefault();
    const trimmed = cityName.trim();
    if (!trimmed) return;

    if (editingCity) {
      await updateCity.mutateAsync({
        id: editingCity.id,
        name: trimmed,
        regionId: editingCity.regionId,
      });
    } else {
      await createCity.mutateAsync({ name: trimmed, regionId: selectedRegionId });
    }
    setCityModalOpen(false);
  }

  async function handleConfirmDelete() {
    if (!deleteTarget) return;
    if (deleteTarget.kind === 'region') {
      await deleteRegion.mutateAsync(deleteTarget.id);
      if (selectedRegionId === deleteTarget.id) setSelectedRegionId('');
    } else {
      await deleteCity.mutateAsync(deleteTarget.id);
    }
    setDeleteTarget(null);
  }

  return (
    <div className="grid grid-cols-1 gap-5 md:grid-cols-2">
      <Card className="p-5">
        <div className="mb-4 flex items-center justify-between gap-2">
          <h3 className="font-bold text-gold-300">
            Регионы ({regionsQuery.data?.length ?? 0})
          </h3>
          <Button
            type="button"
            size="sm"
            leftIcon={<Plus className="h-3.5 w-3.5" />}
            onClick={() => {
              setEditingRegion(null);
              setRegionName('');
              setRegionModalOpen(true);
            }}
          >
            Добавить
          </Button>
        </div>

        <div className="max-h-[460px] space-y-2 overflow-y-auto pr-1">
          {(regionsQuery.data ?? []).map((region) => {
            const active = region.id === selectedRegionId;
            return (
              <div
                key={region.id}
                role="button"
                tabIndex={0}
                aria-pressed={active}
                onClick={() => setSelectedRegionId(region.id)}
                onKeyDown={(e) => {
                  if (e.key === 'Enter' || e.key === ' ') {
                    e.preventDefault();
                    setSelectedRegionId(region.id);
                  }
                }}
                className={cn(
                  'flex cursor-pointer items-center justify-between gap-2 rounded-xl border px-3 py-2.5 transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ember-500/70',
                  active
                    ? 'border-ember-500/70 bg-ember-500/15'
                    : 'border-white/8 bg-obsidian-900/70 hover:border-gold-400/35',
                )}
              >
                <span className="truncate text-sm font-semibold text-white">{region.name}</span>
                <div className="flex shrink-0 gap-1" onClick={(e) => e.stopPropagation()}>
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    className="h-8 w-8"
                    aria-label={`Редактировать ${region.name}`}
                    onClick={() => {
                      setEditingRegion(region);
                      setRegionName(region.name);
                      setRegionModalOpen(true);
                    }}
                  >
                    <Edit3 className="h-3.5 w-3.5" />
                  </Button>
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    className="h-8 w-8 text-red-400"
                    aria-label={`Удалить ${region.name}`}
                    onClick={() =>
                      setDeleteTarget({ kind: 'region', id: region.id, name: region.name })
                    }
                  >
                    <Trash2 className="h-3.5 w-3.5" />
                  </Button>
                </div>
              </div>
            );
          })}
        </div>
      </Card>

      <Card className="p-5">
        <div className="mb-4 flex items-center justify-between gap-2">
          <h3 className="font-bold text-gold-300">Города</h3>
          <Button
            type="button"
            size="sm"
            disabled={!selectedRegionId}
            leftIcon={<Plus className="h-3.5 w-3.5" />}
            onClick={() => {
              setEditingCity(null);
              setCityName('');
              setCityModalOpen(true);
            }}
          >
            Добавить
          </Button>
        </div>

        {!selectedRegionId ? (
          <p className="py-12 text-center text-sm text-zinc-500">Выберите регион слева</p>
        ) : (
          <div className="max-h-[460px] space-y-2 overflow-y-auto pr-1">
            {(citiesQuery.data ?? []).map((city) => (
              <div
                key={city.id}
                className="flex items-center justify-between gap-2 rounded-xl border border-white/8 bg-obsidian-900/70 px-3 py-2.5"
              >
                <span className="truncate text-sm font-semibold text-white">{city.name}</span>
                <div className="flex shrink-0 gap-1">
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    className="h-8 w-8"
                    aria-label={`Редактировать ${city.name}`}
                    onClick={() => {
                      setEditingCity(city);
                      setCityName(city.name);
                      setCityModalOpen(true);
                    }}
                  >
                    <Edit3 className="h-3.5 w-3.5" />
                  </Button>
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    className="h-8 w-8 text-red-400"
                    aria-label={`Удалить ${city.name}`}
                    onClick={() =>
                      setDeleteTarget({ kind: 'city', id: city.id, name: city.name })
                    }
                  >
                    <Trash2 className="h-3.5 w-3.5" />
                  </Button>
                </div>
              </div>
            ))}
            {(citiesQuery.data?.length ?? 0) === 0 && (
              <p className="py-8 text-center text-sm text-zinc-500">Городов пока нет</p>
            )}
          </div>
        )}
      </Card>

      <Modal
        open={regionModalOpen}
        onClose={() => setRegionModalOpen(false)}
        title={editingRegion ? 'Редактировать регион' : 'Новый регион'}
        size="sm"
      >
        <form onSubmit={handleRegionSubmit} className="space-y-4">
          <Input
            label="Название региона *"
            value={regionName}
            onChange={(e) => setRegionName(e.target.value)}
            required
          />
          <div className="flex justify-end gap-2">
            <Button type="button" variant="secondary" onClick={() => setRegionModalOpen(false)}>
              Отмена
            </Button>
            <Button type="submit" isLoading={createRegion.isPending || updateRegion.isPending}>
              Сохранить
            </Button>
          </div>
        </form>
      </Modal>

      <Modal
        open={cityModalOpen}
        onClose={() => setCityModalOpen(false)}
        title={editingCity ? 'Редактировать город' : 'Новый город'}
        size="sm"
      >
        <form onSubmit={handleCitySubmit} className="space-y-4">
          <Input
            label="Название города *"
            value={cityName}
            onChange={(e) => setCityName(e.target.value)}
            required
          />
          <div className="flex justify-end gap-2">
            <Button type="button" variant="secondary" onClick={() => setCityModalOpen(false)}>
              Отмена
            </Button>
            <Button type="submit" isLoading={createCity.isPending || updateCity.isPending}>
              Сохранить
            </Button>
          </div>
        </form>
      </Modal>

      <ConfirmDialog
        open={Boolean(deleteTarget)}
        onClose={() => setDeleteTarget(null)}
        onConfirm={handleConfirmDelete}
        title="Удалить локацию?"
        description={deleteTarget ? `Запись «${deleteTarget.name}» будет удалена.` : ''}
        confirmLabel="Удалить"
        isLoading={deleteRegion.isPending || deleteCity.isPending}
      />
    </div>
  );
}
