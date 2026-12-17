import {
  forwardRef,
  useCallback,
  useEffect,
  useId,
  useMemo,
  useRef,
  useState,
  type ChangeEvent,
  type SelectHTMLAttributes,
} from 'react';
import { createPortal } from 'react-dom';
import { AnimatePresence, motion } from 'motion/react';
import { Check, ChevronDown } from 'lucide-react';
import { cn } from '@/shared/lib/cn';
import { useSelectDropdown, type NormalizedSelectOption } from './useSelectDropdown';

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

const DROPDOWN_EASE = [0.22, 1, 0.36, 1] as const;

export const Select = forwardRef<HTMLSelectElement, SelectProps>(function Select(
  {
    label,
    error,
    hint,
    placeholder,
    options,
    className,
    id,
    value,
    defaultValue,
    disabled,
    onChange,
    onBlur,
    'aria-label': ariaLabel,
    ...rest
  },
  forwardedRef,
) {
  const generatedId = useId();
  const selectId = id ?? generatedId;
  const listboxId = `${selectId}-listbox`;

  const localSelectRef = useRef<HTMLSelectElement | null>(null);
  const isControlled = value !== undefined;
  const [internalValue, setInternalValue] = useState<string>(() =>
    defaultValue !== undefined ? String(defaultValue) : '',
  );

  const setSelectRef = useCallback(
    (node: HTMLSelectElement | null) => {
      localSelectRef.current = node;
      if (typeof forwardedRef === 'function') {
        forwardedRef(node);
      } else if (forwardedRef) {
        forwardedRef.current = node;
      }
    },
    [forwardedRef],
  );

  useEffect(() => {
    if (!isControlled && localSelectRef.current) {
      const domVal = localSelectRef.current.value;
      if (domVal !== internalValue) {
        setInternalValue(domVal);
      }
    }
  }, [isControlled, internalValue, options]);

  const currentValue = isControlled ? String(value) : internalValue;

  const allOptions = useMemo<ReadonlyArray<NormalizedSelectOption>>(() => {
    if (placeholder === undefined) return options;
    return [{ value: '', label: placeholder, isPlaceholder: true }, ...options];
  }, [options, placeholder]);

  const selectedOption = useMemo(
    () => allOptions.find((opt) => opt.value === currentValue),
    [allOptions, currentValue],
  );

  const handleSelectOption = useCallback(
    (nextValue: string) => {
      if (currentValue === nextValue) return;
      const el = localSelectRef.current;
      if (el) {
        const nativeSetter = Object.getOwnPropertyDescriptor(
          window.HTMLSelectElement.prototype,
          'value',
        )?.set;
        nativeSetter?.call(el, nextValue);
        el.dispatchEvent(new Event('change', { bubbles: true }));
      }
      if (!isControlled) {
        setInternalValue(nextValue);
      }
    },
    [currentValue, isControlled],
  );

  const {
    isOpen,
    highlightedIndex,
    setHighlightedIndex,
    menuPos,
    triggerRef,
    menuRef,
    toggleMenu,
    closeMenu,
    handleTriggerKeyDown,
  } = useSelectDropdown({
    options: allOptions,
    currentValue,
    disabled,
    onSelect: handleSelectOption,
  });

  function handleNativeChange(event: ChangeEvent<HTMLSelectElement>) {
    if (!isControlled) {
      setInternalValue(event.target.value);
    }
    onChange?.(event);
  }

  const displayLabel = selectedOption?.label ?? placeholder ?? allOptions[0]?.label ?? '';
  const isShowingPlaceholder =
    Boolean(selectedOption?.isPlaceholder) ||
    (!selectedOption && placeholder !== undefined && currentValue === '');

  const menuPortal =
    typeof document !== 'undefined'
      ? createPortal(
          <AnimatePresence>
            {isOpen && menuPos && (
              <motion.div
                ref={menuRef}
                id={listboxId}
                role="listbox"
                aria-label={ariaLabel ?? label}
                initial={{ opacity: 0, y: menuPos.openUpward ? 6 : -6, scale: 0.985 }}
                animate={{ opacity: 1, y: 0, scale: 1 }}
                exit={{ opacity: 0, y: menuPos.openUpward ? 4 : -4, scale: 0.985 }}
                transition={{ duration: 0.14, ease: DROPDOWN_EASE }}
                style={{
                  position: 'fixed',
                  left: menuPos.left,
                  width: menuPos.width,
                  top: menuPos.top,
                  bottom: menuPos.bottom,
                  maxHeight: menuPos.maxHeight,
                }}
                className="z-[70] overflow-y-auto overscroll-contain rounded-xl border border-white/12 bg-obsidian-900/98 p-1.5 shadow-[0_18px_42px_-10px_rgba(0,0,0,0.8),0_0_0_1px_rgba(255,255,255,0.04)] backdrop-blur-xl"
              >
                {allOptions.map((opt, idx) => {
                  const isSelected = opt.value === currentValue;
                  const isHighlighted = idx === highlightedIndex;
                  return (
                    <button
                      key={`${opt.isPlaceholder ? '__placeholder__' : ''}${opt.value}`}
                      id={`${listboxId}-opt-${idx}`}
                      type="button"
                      role="option"
                      aria-selected={isSelected}
                      data-option-index={idx}
                      disabled={opt.disabled}
                      onMouseEnter={() => {
                        if (!opt.disabled) setHighlightedIndex(idx);
                      }}
                      onClick={() => {
                        if (opt.disabled) return;
                        handleSelectOption(opt.value);
                        closeMenu();
                        triggerRef.current?.focus();
                      }}
                      className={cn(
                        'flex w-full cursor-pointer items-center justify-between gap-2 rounded-lg px-2.5 py-2 text-left text-sm leading-snug transition-colors duration-100',
                        opt.disabled && 'cursor-not-allowed opacity-40',
                        !opt.disabled && isSelected
                          ? 'bg-gold-400/12 font-medium text-gold-300'
                          : !opt.disabled && isHighlighted
                            ? 'bg-white/[0.07] text-white'
                            : opt.isPlaceholder
                              ? 'text-zinc-400 hover:bg-white/[0.06] hover:text-zinc-200'
                              : 'text-zinc-200 hover:bg-white/[0.06] hover:text-white',
                      )}
                    >
                      <span className="min-w-0 break-words">{opt.label}</span>
                      {isSelected && (
                        <Check className="h-3.5 w-3.5 shrink-0 text-gold-400" />
                      )}
                    </button>
                  );
                })}
              </motion.div>
            )}
          </AnimatePresence>,
          document.body,
        )
      : null;

  return (
    <div className="w-full space-y-1.5">
      {label && (
        <label
          htmlFor={selectId}
          className="block text-xs font-semibold tracking-wide text-zinc-300"
        >
          {label}
        </label>
      )}

      <div className="relative">
        <select
          ref={setSelectRef}
          tabIndex={-1}
          aria-hidden="true"
          value={value}
          defaultValue={defaultValue}
          disabled={disabled}
          onChange={handleNativeChange}
          onBlur={onBlur}
          className="sr-only pointer-events-none"
          {...rest}
        >
          {placeholder !== undefined && <option value="">{placeholder}</option>}
          {options.map((opt) => (
            <option key={opt.value} value={opt.value} disabled={opt.disabled}>
              {opt.label}
            </option>
          ))}
        </select>

        <button
          ref={triggerRef}
          id={selectId}
          type="button"
          role="combobox"
          aria-expanded={isOpen}
          aria-haspopup="listbox"
          aria-controls={isOpen ? listboxId : undefined}
          aria-activedescendant={
            isOpen && highlightedIndex >= 0 ? `${listboxId}-opt-${highlightedIndex}` : undefined
          }
          aria-label={ariaLabel}
          disabled={disabled}
          onClick={toggleMenu}
          onKeyDown={handleTriggerKeyDown}
          className={cn(
            'flex h-10 w-full cursor-pointer items-center justify-between gap-2 rounded-xl border bg-obsidian-900/95 px-3.5 pr-9 text-left text-sm leading-normal transition-colors focus:outline-none focus:ring-2',
            error
              ? 'border-red-500/60 focus:border-red-400 focus:ring-red-500/20'
              : isOpen
                ? 'border-ember-500/80 ring-2 ring-ember-500/20'
                : 'border-white/10 hover:border-white/20 focus:border-ember-500/80 focus:ring-ember-500/20',
            'disabled:cursor-not-allowed disabled:opacity-50',
            className,
          )}
        >
          <span
            className={cn(
              'min-w-0 flex-1 truncate',
              isShowingPlaceholder ? 'text-zinc-400' : 'text-white',
            )}
          >
            {displayLabel}
          </span>
        </button>

        <ChevronDown
          className={cn(
            'pointer-events-none absolute right-3 top-1/2 h-4 w-4 -translate-y-1/2 text-zinc-400 transition-transform duration-150',
            isOpen && 'rotate-180 text-gold-400',
          )}
        />
      </div>

      {menuPortal}
      {error && <p className="text-xs text-red-400">{error}</p>}
      {!error && hint && <p className="text-xs text-zinc-500">{hint}</p>}
    </div>
  );
});
