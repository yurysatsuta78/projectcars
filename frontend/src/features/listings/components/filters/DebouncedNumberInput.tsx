import { useEffect, useState } from 'react';
import { Input, type InputProps } from '@/shared/ui';

const DEFAULT_DEBOUNCE_MS = 350;

export interface DebouncedNumberInputProps
  extends Omit<InputProps, 'type' | 'value' | 'onChange'> {
  value?: number;
  onCommit: (value: number | undefined) => void;
  debounceMs?: number;
}

function parseOptionalNumber(raw: string): number | undefined {
  if (raw.trim() === '') return undefined;
  const parsed = Number(raw);
  return Number.isFinite(parsed) && parsed >= 0 ? parsed : undefined;
}

export function DebouncedNumberInput({
  value,
  onCommit,
  debounceMs = DEFAULT_DEBOUNCE_MS,
  ...rest
}: DebouncedNumberInputProps) {
  const externalText = value !== undefined ? String(value) : '';
  const [draft, setDraft] = useState(externalText);

  useEffect(() => {
    setDraft(externalText);
  }, [externalText]);

  useEffect(() => {
    if (draft === externalText) return;

    const timer = window.setTimeout(() => {
      onCommit(parseOptionalNumber(draft));
    }, debounceMs);

    return () => window.clearTimeout(timer);
  }, [draft, externalText, debounceMs, onCommit]);

  function flushNow() {
    if (draft !== externalText) {
      onCommit(parseOptionalNumber(draft));
    }
  }

  return (
    <Input
      type="number"
      value={draft}
      onChange={(e) => setDraft(e.target.value)}
      onBlur={flushNow}
      onKeyDown={(e) => {
        if (e.key === 'Enter') {
          flushNow();
        }
      }}
      {...rest}
    />
  );
}
