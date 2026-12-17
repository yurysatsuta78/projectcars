import { forwardRef, useId, type InputHTMLAttributes } from 'react';
import { Check } from 'lucide-react';
import { cn } from '@/shared/lib/cn';

export interface CheckboxProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'type'> {
  label: string;
  description?: string;
}

export const Checkbox = forwardRef<HTMLInputElement, CheckboxProps>(function Checkbox(
  { label, description, className, id, ...rest },
  ref,
) {
  const generatedId = useId();
  const checkboxId = id ?? generatedId;

  return (
    <label
      htmlFor={checkboxId}
      className={cn(
        'group flex cursor-pointer items-start gap-2.5 select-none',
        rest.disabled && 'cursor-not-allowed opacity-50',
        className,
      )}
    >
      <span className="relative mt-0.5 flex h-4.5 w-4.5 shrink-0 items-center justify-center">
        <input
          ref={ref}
          id={checkboxId}
          type="checkbox"
          className="peer sr-only"
          {...rest}
        />
        <span className="h-4.5 w-4.5 rounded-md border border-white/20 bg-obsidian-900 transition-colors peer-checked:border-ember-500 peer-checked:bg-ember-500 peer-focus-visible:ring-2 peer-focus-visible:ring-ember-500/60 group-hover:border-gold-400/50" />
        <Check className="pointer-events-none absolute h-3 w-3 text-white opacity-0 transition-opacity peer-checked:opacity-100" />
      </span>
      <span className="space-y-0.5">
        <span className="block text-sm text-zinc-200 transition-colors group-hover:text-white">
          {label}
        </span>
        {description && <span className="block text-xs text-zinc-500">{description}</span>}
      </span>
    </label>
  );
});
