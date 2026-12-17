import { useEffect, useRef } from 'react';
import { useBlocker } from 'react-router-dom';
import { ConfirmDialog } from '@/shared/ui/ConfirmDialog';

export interface UnsavedChangesPromptProps {
  when: boolean;
  bypass?: () => boolean;
}

export function UnsavedChangesPrompt({ when, bypass }: UnsavedChangesPromptProps) {
  const whenRef = useRef(when);
  const bypassRef = useRef(bypass);
  whenRef.current = when;
  bypassRef.current = bypass;

  const blocker = useBlocker(() => {
    if (bypassRef.current?.()) return false;
    return whenRef.current;
  });

  useEffect(() => {
    if (!when) return;

    const handleBeforeUnload = (event: BeforeUnloadEvent) => {
      if (bypassRef.current?.()) return;
      event.preventDefault();
      event.returnValue = '';
    };

    window.addEventListener('beforeunload', handleBeforeUnload);
    return () => window.removeEventListener('beforeunload', handleBeforeUnload);
  }, [when]);

  return (
    <ConfirmDialog
      open={blocker.state === 'blocked'}
      onClose={() => blocker.reset?.()}
      onConfirm={() => blocker.proceed?.()}
      title="Есть несохранённые изменения"
      description="Если вы покинете страницу сейчас, введённые данные будут потеряны. Продолжить?"
      confirmLabel="Покинуть страницу"
      cancelLabel="Остаться"
      variant="danger"
    />
  );
}
