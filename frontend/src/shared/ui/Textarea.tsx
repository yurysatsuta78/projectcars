import { forwardRef, useId, type TextareaHTMLAttributes } from 'react';
import { cn } from '@/shared/lib/cn';

export interface TextareaProps extends TextareaHTMLAttributes<HTMLTextAreaElement> {
  label?: string;
  error?: string;
  hint?: string;
}

export const Textarea = forwardRef<HTMLTextAreaElement, TextareaProps>(function Textarea(
  { label, error, hint, className, id, ...rest },
  ref,
) {
  const generatedId = useId();
  const textareaId = id ?? generatedId;

  return (
    <div className="w-full space-y-1.5">
      {(label || error) && (
        <div className="flex items-baseline justify-between gap-2">
          {label ? (
            <label htmlFor={textareaId} className="shrink-0 text-xs font-semibold tracking-wide text-zinc-300">
              {label}
            </label>
          ) : (
            <span />
          )}
          {error && (
            <span className="min-w-0 truncate text-right text-[11px] font-medium text-red-400" title={error}>
              {error}
            </span>
          )}
        </div>
      )}
      <textarea
        ref={ref}
        id={textareaId}
        className={cn(
          'min-h-[110px] w-full rounded-xl border bg-obsidian-900/90 p-3.5 text-sm text-white transition-colors focus:outline-none focus:ring-2',
          error
            ? 'border-red-500/60 placeholder:text-red-400/80 focus:border-red-400 focus:ring-red-500/20'
            : 'border-white/10 placeholder:text-zinc-500 hover:border-white/20 focus:border-ember-500/80 focus:ring-ember-500/20',
          'disabled:cursor-not-allowed disabled:opacity-50',
          className,
        )}
        {...rest}
      />
      {hint && <p className="text-xs text-zinc-500">{hint}</p>}
    </div>
  );
});
