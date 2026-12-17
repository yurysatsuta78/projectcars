import { useEffect, useMemo, useRef, useState, type DragEvent } from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { ChevronLeft, ChevronRight, ImagePlus, Star, Trash2, UploadCloud } from 'lucide-react';
import {
  ACCEPTED_IMAGE_TYPES,
  MAX_CAR_IMAGES,
  MAX_IMAGE_SIZE_BYTES,
} from '@/shared/config/carConstants';
import { cn } from '@/shared/lib/cn';
import { useToast } from '@/shared/ui';
import { normalizeImageFile } from '@/features/listings/utils/normalizeImageFile';

export interface ImageDropzoneProps {
  files: File[];
  onChange: (files: File[]) => void;
  maxFiles?: number;
  disabled?: boolean;
}

export function ImageDropzone({
  files,
  onChange,
  maxFiles = MAX_CAR_IMAGES,
  disabled = false,
}: ImageDropzoneProps) {
  const inputRef = useRef<HTMLInputElement | null>(null);
  const [draggingExternal, setDraggingExternal] = useState(false);
  const [draggedIndex, setDraggedIndex] = useState<number | null>(null);
  const toast = useToast();

  const previews = useMemo(
    () =>
      files.map((file) => ({
        key: `${file.name}-${file.size}-${file.lastModified}`,
        file,
        url: URL.createObjectURL(file),
      })),
    [files],
  );

  useEffect(() => {
    return () => {
      for (const item of previews) {
        URL.revokeObjectURL(item.url);
      }
    };
  }, [previews]);

  async function addFiles(incoming: FileList | File[]) {
    const incomingArray = Array.from(incoming);
    const remaining = maxFiles - files.length;

    if (remaining <= 0) {
      toast.info(`Максимум ${maxFiles} фотографий`);
      return;
    }

    const candidates: File[] = [];
    for (const file of incomingArray) {
      if (!ACCEPTED_IMAGE_TYPES.includes(file.type as (typeof ACCEPTED_IMAGE_TYPES)[number])) {
        toast.error(`Неподдерживаемый формат: ${file.name}`, 'Допустимы JPEG, PNG, WebP или AVIF.');
        continue;
      }
      if (file.size > MAX_IMAGE_SIZE_BYTES) {
        toast.error(`Файл слишком большой: ${file.name}`, 'Максимум 10 МБ на изображение.');
        continue;
      }
      candidates.push(file);
    }

    if (candidates.length === 0) return;

    const toProcess = candidates.slice(0, remaining);
    if (candidates.length > remaining) {
      toast.info(`Добавлены первые ${remaining} фото (лимит ${maxFiles})`);
    }

    const normalized = await Promise.all(
      toProcess.map(async (file) => {
        const result = await normalizeImageFile(file);
        if (!result) {
          toast.error(`Не удалось обработать фото: ${file.name}`, 'Файл повреждён или не поддерживается.');
          return null;
        }
        if (result.size > MAX_IMAGE_SIZE_BYTES) {
          toast.error(`Файл слишком большой: ${file.name}`, 'Максимум 10 МБ на изображение.');
          return null;
        }
        return result;
      }),
    );

    const valid = normalized.filter((item): item is File => item !== null);
    if (valid.length > 0) {
      onChange([...files, ...valid]);
    }
  }

  function handleDrop(event: DragEvent<HTMLDivElement>) {
    event.preventDefault();
    setDraggingExternal(false);
    if (disabled || draggedIndex !== null) return;
    if (event.dataTransfer.files.length > 0) {
      addFiles(event.dataTransfer.files);
    }
  }

  function moveFile(fromIdx: number, toIdx: number) {
    if (fromIdx === toIdx || toIdx < 0 || toIdx >= files.length) return;
    const next = [...files];
    const [moved] = next.splice(fromIdx, 1);
    if (!moved) return;
    next.splice(toIdx, 0, moved);
    onChange(next);
  }

  function removeAt(index: number) {
    onChange(files.filter((_, i) => i !== index));
  }

  return (
    <div className="space-y-4">
      <div
        role="button"
        tabIndex={disabled ? -1 : 0}
        onKeyDown={(e) => {
          if (!disabled && (e.key === 'Enter' || e.key === ' ')) {
            e.preventDefault();
            inputRef.current?.click();
          }
        }}
        onDragOver={(e) => {
          e.preventDefault();
          if (!disabled && draggedIndex === null) setDraggingExternal(true);
        }}
        onDragLeave={() => setDraggingExternal(false)}
        onDrop={handleDrop}
        onClick={() => !disabled && inputRef.current?.click()}
        className={cn(
          'flex cursor-pointer flex-col items-center justify-center rounded-2xl border-2 border-dashed px-6 py-8 text-center transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ember-500/70',
          draggingExternal
            ? 'border-ember-400 bg-ember-500/10'
            : 'border-white/15 bg-obsidian-900/60 hover:border-gold-400/50 hover:bg-obsidian-900',
          disabled && 'pointer-events-none opacity-50',
        )}
      >
        <input
          ref={inputRef}
          type="file"
          multiple
          accept="image/jpeg,image/png,image/webp"
          className="hidden"
          onChange={(e) => {
            if (e.target.files) {
              addFiles(e.target.files);
              e.target.value = '';
            }
          }}
        />
        <div className="flex h-12 w-12 items-center justify-center rounded-2xl border border-gold-400/25 bg-ember-500/10 text-gold-400">
          {draggingExternal ? <UploadCloud className="h-6 w-6" /> : <ImagePlus className="h-6 w-6" />}
        </div>
        <p className="mt-3 text-sm font-semibold text-white">
          Перетащите фото сюда или нажмите для выбора
        </p>
        <p className="mt-1 text-xs text-zinc-400">
          JPEG, PNG, WebP · до 10 МБ каждое · осталось слотов: {Math.max(0, maxFiles - files.length)} из {maxFiles}
        </p>
      </div>

      {previews.length > 0 && (
        <div className="space-y-2">
          <p className="text-xs text-zinc-400">
            Меняйте порядок перетаскиванием или стрелками — первое фото станет главным.
          </p>
          <div className="grid grid-cols-2 gap-3 sm:grid-cols-4 md:grid-cols-5">
            <AnimatePresence mode="popLayout">
              {previews.map((item, idx) => (
                <motion.div
                  key={`${item.key}-${idx}`}
                  layout
                  draggable={!disabled}
                  onDragStart={() => setDraggedIndex(idx)}
                  onDragOver={(e) => e.preventDefault()}
                  onDrop={(e) => {
                    e.preventDefault();
                    e.stopPropagation();
                    if (draggedIndex !== null && draggedIndex !== idx) {
                      moveFile(draggedIndex, idx);
                    }
                    setDraggedIndex(null);
                  }}
                  onDragEnd={() => setDraggedIndex(null)}
                  initial={{ opacity: 0, scale: 0.9 }}
                  animate={{ opacity: 1, scale: 1 }}
                  exit={{ opacity: 0, scale: 0.85 }}
                  transition={{ duration: 0.18 }}
                  className={cn(
                    'group relative aspect-[4/3] cursor-grab overflow-hidden rounded-xl border bg-obsidian-950 active:cursor-grabbing',
                    draggedIndex === idx ? 'border-ember-400 opacity-60' : 'border-white/10',
                  )}
                >
                  <img
                    src={item.url}
                    alt={item.file.name}
                    className="pointer-events-none h-full w-full object-cover"
                  />
                  {idx === 0 && (
                    <span className="absolute top-2 left-2 rounded-md bg-ember-500/90 px-1.5 py-0.5 text-[10px] font-bold text-white">
                      Главное
                    </span>
                  )}
                  <button
                    type="button"
                    onClick={() => removeAt(idx)}
                    aria-label="Убрать фото"
                    className="absolute top-2 right-2 flex h-7 w-7 cursor-pointer items-center justify-center rounded-lg bg-black/75 text-red-300 opacity-90 transition-colors hover:bg-red-500 hover:text-white"
                  >
                    <Trash2 className="h-3.5 w-3.5" />
                  </button>

                  {previews.length > 1 && (
                    <div className="absolute inset-x-0 bottom-0 flex items-center justify-between bg-gradient-to-t from-black/85 to-transparent p-1.5">
                      <div className="flex gap-1">
                        <button
                          type="button"
                          disabled={idx === 0}
                          onClick={() => moveFile(idx, idx - 1)}
                          aria-label="Переместить влево"
                          className="flex h-6 w-6 cursor-pointer items-center justify-center rounded-md bg-obsidian-900/90 text-zinc-200 hover:bg-obsidian-700 disabled:opacity-30"
                        >
                          <ChevronLeft className="h-3.5 w-3.5" />
                        </button>
                        <button
                          type="button"
                          disabled={idx === previews.length - 1}
                          onClick={() => moveFile(idx, idx + 1)}
                          aria-label="Переместить вправо"
                          className="flex h-6 w-6 cursor-pointer items-center justify-center rounded-md bg-obsidian-900/90 text-zinc-200 hover:bg-obsidian-700 disabled:opacity-30"
                        >
                          <ChevronRight className="h-3.5 w-3.5" />
                        </button>
                      </div>
                      {idx > 0 && (
                        <button
                          type="button"
                          onClick={() => moveFile(idx, 0)}
                          title="Сделать главным"
                          aria-label="Сделать главным"
                          className="flex h-6 w-6 cursor-pointer items-center justify-center rounded-md bg-obsidian-900/90 text-gold-300 hover:bg-gold-400 hover:text-obsidian-950"
                        >
                          <Star className="h-3.5 w-3.5" />
                        </button>
                      )}
                    </div>
                  )}
                </motion.div>
              ))}
            </AnimatePresence>
          </div>
        </div>
      )}
    </div>
  );
}
