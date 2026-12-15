import { useEffect, useId, useMemo, useState } from 'react';
import { ImagePlus, X } from 'lucide-react';
import { ACCEPTED_IMAGE_TYPES, MAX_IMAGE_SIZE_BYTES } from '@/shared/config/carConstants';

export interface AdminImageInputProps {
  label: string;
  file: File | null;
  existingImageUrl?: string | null;
  required?: boolean;
  maxSizeBytes?: number;
  error?: string | null;
  onChange: (file: File | null) => void;
}

export function AdminImageInput({
  label,
  file,
  existingImageUrl,
  required = false,
  maxSizeBytes = MAX_IMAGE_SIZE_BYTES,
  error,
  onChange,
}: AdminImageInputProps) {
  const inputId = useId();
  const [validationError, setValidationError] = useState<string | null>(null);
  const maxSizeMb = Math.round(maxSizeBytes / (1024 * 1024));

  const previewUrl = useMemo(() => (file ? URL.createObjectURL(file) : null), [file]);

  useEffect(() => {
    return () => {
      if (previewUrl) URL.revokeObjectURL(previewUrl);
    };
  }, [previewUrl]);

  function handleFileSelect(selected: File | null) {
    setValidationError(null);
    if (!selected) {
      onChange(null);
      return;
    }

    if (!ACCEPTED_IMAGE_TYPES.includes(selected.type as (typeof ACCEPTED_IMAGE_TYPES)[number])) {
      setValidationError('Допустимы только JPEG, PNG или WebP.');
      onChange(null);
      return;
    }

    if (selected.size > maxSizeBytes) {
      setValidationError(`Максимальный размер изображения — ${maxSizeMb} МБ.`);
      onChange(null);
      return;
    }

    onChange(selected);
  }

  const displayPreview = previewUrl ?? existingImageUrl ?? null;
  const activeError = validationError ?? error;

  return (
    <div className="space-y-2">
      <label htmlFor={inputId} className="block text-xs font-semibold tracking-wide text-zinc-300">
        {label} {required ? '*' : '(опционально)'}
      </label>

      <div className="flex items-center gap-3">
        {displayPreview ? (
          <div className="relative h-14 w-14 shrink-0 overflow-hidden rounded-xl border border-white/15 bg-obsidian-950 p-1">
            <img src={displayPreview} alt="Предпросмотр" className="h-full w-full object-contain" />
            {file && (
              <button
                type="button"
                onClick={() => handleFileSelect(null)}
                aria-label="Убрать выбранный файл"
                className="absolute top-0.5 right-0.5 flex h-5 w-5 cursor-pointer items-center justify-center rounded-full bg-black/80 text-zinc-200 hover:bg-red-500 hover:text-white"
              >
                <X className="h-3 w-3" />
              </button>
            )}
          </div>
        ) : (
          <div className="flex h-14 w-14 shrink-0 items-center justify-center rounded-xl border border-dashed border-white/15 bg-obsidian-950 text-zinc-600">
            <ImagePlus className="h-5 w-5" />
          </div>
        )}

        <div className="min-w-0 flex-1">
          <input
            id={inputId}
            type="file"
            accept="image/jpeg,image/png,image/webp"
            onChange={(e) => {
              handleFileSelect(e.target.files?.[0] ?? null);
              e.target.value = '';
            }}
            className="block w-full text-xs text-zinc-300 file:mr-3 file:cursor-pointer file:rounded-lg file:border-0 file:bg-ember-500/20 file:px-3 file:py-2 file:font-semibold file:text-gold-300 hover:file:bg-ember-500/30"
          />
          <p className="mt-1 text-[11px] text-zinc-500">JPEG, PNG, WebP · до {maxSizeMb} МБ</p>
        </div>
      </div>

      {activeError && <p className="text-xs text-red-400">{activeError}</p>}
    </div>
  );
}
