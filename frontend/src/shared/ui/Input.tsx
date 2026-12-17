import { forwardRef, useId, type InputHTMLAttributes, type ReactNode } from 'react';
import { cn } from '@/shared/lib/cn';

export interface InputProps extends InputHTMLAttributes<HTMLInputElement> {
  label?: string;
  error?: string;
  hint?: string;
  leftIcon?: ReactNode;
  rightSlot?: ReactNode;
}

export const Input = forwardRef<HTMLInputElement, InputProps>(function Input(
  { label, error, hint, leftIcon, rightSlot, className, id, ...rest },
  ref,
) {
  const generatedId = useId();
  const inputId = id ?? generatedId;

  return (
    <div className="w-full space-y-1.5">
      {(label || error) && (
        <div className="flex items-baseline justify-between gap-2">
          {label ? (
            <label htmlFor={inputId} className="shrink-0 text-xs font-semibold tracking-wide text-zinc-300">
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
      <div className="relative flex items-center">
        {leftIcon && (
          <span className="pointer-events-none absolute left-3.5 text-zinc-400">{leftIcon}</span>
        )}
        <input
          ref={ref}
          id={inputId}
          className={cn(
            'h-10 w-full rounded-xl border bg-obsidian-900/90 px-3.5 text-sm text-white transition-colors focus:outline-none focus:ring-2',
            leftIcon && 'pl-10',
            rightSlot && 'pr-10',
            error
              ? 'border-red-500/60 placeholder:text-red-400/80 focus:border-red-400 focus:ring-red-500/20'
              : 'border-white/10 placeholder:text-zinc-400 hover:border-white/20 focus:border-ember-500/80 focus:ring-ember-500/20',
            'disabled:cursor-not-allowed disabled:opacity-50',
            className,
          )}
          {...rest}
        />
        {rightSlot && (
          <span className="absolute right-3 flex items-center text-xs text-zinc-400">{rightSlot}</span>
        )}
      </div>
      {hint && <p className="text-xs text-zinc-500">{hint}</p>}
    </div>
  );
});
