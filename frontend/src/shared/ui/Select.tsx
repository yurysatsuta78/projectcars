import { forwardRef, useId, type SelectHTMLAttributes } from 'react';
import { ChevronDown } from 'lucide-react';
import { cn } from '@/shared/lib/cn';

export interface SelectOption {
  value: string;
  label: string;
  disabled?: boolean;
}

export interface SelectProps extends SelectHTMLAttributes<HTMLSelectElement> {
  label?: string;
  error?: string;
  hint?: string;
  placeholder?: string;
  options: ReadonlyArray<SelectOption>;
}

export const Select = forwardRef<HTMLSelectElement, SelectProps>(function Select(
  { label, error, hint, placeholder, options, className, id, ...rest },
  ref,
) {
  const generatedId = useId();
  const selectId = id ?? generatedId;

  return (
    <div className="w-full space-y-1.5">
      {label && (
        <label htmlFor={selectId} className="block text-xs font-semibold tracking-wide text-zinc-300">
          {label}
        </label>
      )}
      <div className="relative">
        <select
          ref={ref}
          id={selectId}
          style={{ appearance: 'none', WebkitAppearance: 'none', MozAppearance: 'none' }}
          className={cn(
            'h-10 w-full cursor-pointer appearance-none rounded-xl border bg-obsidian-900/95 px-3.5 py-0 pr-9 text-sm leading-normal text-white transition-colors focus:outline-none focus:ring-2',
            error
              ? 'border-red-500/60 focus:border-red-400 focus:ring-red-500/20'
              : 'border-white/10 hover:border-white/20 focus:border-ember-500/80 focus:ring-ember-500/20',
            'disabled:cursor-not-allowed disabled:opacity-50',
            className,
          )}
          {...rest}
        >
          {placeholder !== undefined && (
            <option value="" className="bg-obsidian-900 text-zinc-400">
              {placeholder}
            </option>
          )}
          {options.map((opt) => (
            <option
              key={opt.value}
              value={opt.value}
              disabled={opt.disabled}
              className="bg-obsidian-900 text-white"
            >
              {opt.label}
            </option>
          ))}
        </select>
        <ChevronDown className="pointer-events-none absolute right-3 top-1/2 h-4 w-4 -translate-y-1/2 text-zinc-400" />
      </div>
      {error && <p className="text-xs text-red-400">{error}</p>}
      {!error && hint && <p className="text-xs text-zinc-500">{hint}</p>}
    </div>
  );
});
