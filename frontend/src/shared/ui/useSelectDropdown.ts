import { useCallback, useEffect, useLayoutEffect, useRef, useState, type KeyboardEvent } from 'react';

const MENU_MAX_HEIGHT = 280;
const MENU_GAP = 6;
const MIN_SPACE_BELOW = 220;

export interface DropdownMenuPosition {
  left: number;
  width: number;
  top?: number;
  bottom?: number;
  maxHeight: number;
  openUpward: boolean;
}

export interface NormalizedSelectOption {
  value: string;
  label: string;
  disabled?: boolean;
  isPlaceholder?: boolean;
}

interface UseSelectDropdownArgs {
  options: ReadonlyArray<NormalizedSelectOption>;
  currentValue: string;
  disabled?: boolean;
  onSelect: (value: string) => void;
}

export function useSelectDropdown({
  options,
  currentValue,
  disabled,
  onSelect,
}: UseSelectDropdownArgs) {
  const [isOpen, setIsOpen] = useState(false);
  const [highlightedIndex, setHighlightedIndex] = useState(-1);
  const [menuPos, setMenuPos] = useState<DropdownMenuPosition | null>(null);

  const triggerRef = useRef<HTMLButtonElement | null>(null);
  const menuRef = useRef<HTMLDivElement | null>(null);
  const shouldScrollRef = useRef(false);

  const updatePosition = useCallback(() => {
    const trigger = triggerRef.current;
    if (!trigger) return;

    const rect = trigger.getBoundingClientRect();
    if (rect.bottom < 0 || rect.top > window.innerHeight) {
      setIsOpen(false);
      return;
    }

    const spaceBelow = window.innerHeight - rect.bottom - MENU_GAP;
    const spaceAbove = rect.top - MENU_GAP;
    const openUpward = spaceBelow < MIN_SPACE_BELOW && spaceAbove > spaceBelow;

    setMenuPos({
      left: rect.left,
      width: rect.width,
      top: openUpward ? undefined : rect.bottom + MENU_GAP,
      bottom: openUpward ? window.innerHeight - rect.top + MENU_GAP : undefined,
      maxHeight: Math.min(
        MENU_MAX_HEIGHT,
        Math.max(120, (openUpward ? spaceAbove : spaceBelow) - 8),
      ),
      openUpward,
    });
  }, []);

  const findNextEnabledIndex = useCallback(
    (startIndex: number, delta: 1 | -1) => {
      const len = options.length;
      if (len === 0) return -1;
      for (let step = 1; step <= len; step++) {
        const idx = (startIndex + delta * step + len) % len;
        if (!options[idx]?.disabled) return idx;
      }
      return -1;
    },
    [options],
  );

  const openMenu = useCallback(() => {
    if (disabled) return;
    const activeIdx = options.findIndex((o) => o.value === currentValue && !o.disabled);
    const fallbackIdx = options.findIndex((o) => !o.disabled);
    shouldScrollRef.current = true;
    setHighlightedIndex(activeIdx !== -1 ? activeIdx : fallbackIdx);
    setIsOpen(true);
  }, [disabled, options, currentValue]);

  const closeMenu = useCallback(() => {
    setIsOpen(false);
  }, []);

  const toggleMenu = useCallback(() => {
    if (isOpen) {
      closeMenu();
    } else {
      openMenu();
    }
  }, [isOpen, closeMenu, openMenu]);

  useLayoutEffect(() => {
    if (!isOpen) return;
    updatePosition();
  }, [isOpen, updatePosition]);

  useEffect(() => {
    if (!isOpen) return;

    function handlePointerDown(event: MouseEvent) {
      const target = event.target as Node;
      if (triggerRef.current?.contains(target) || menuRef.current?.contains(target)) {
        return;
      }
      setIsOpen(false);
    }

    function handleScroll(event: Event) {
      if (menuRef.current?.contains(event.target as Node)) return;
      updatePosition();
    }

    document.addEventListener('mousedown', handlePointerDown);
    window.addEventListener('resize', updatePosition);
    window.addEventListener('scroll', handleScroll, true);

    return () => {
      document.removeEventListener('mousedown', handlePointerDown);
      window.removeEventListener('resize', updatePosition);
      window.removeEventListener('scroll', handleScroll, true);
    };
  }, [isOpen, updatePosition]);

  const isMenuMounted = isOpen && menuPos !== null;

  useEffect(() => {
    if (!isMenuMounted || highlightedIndex < 0 || !shouldScrollRef.current) return;
    const optionEl = menuRef.current?.querySelector<HTMLElement>(
      `[data-option-index="${highlightedIndex}"]`,
    );
    if (!optionEl) return;
    shouldScrollRef.current = false;
    optionEl.scrollIntoView({ block: 'nearest' });
  }, [isMenuMounted, highlightedIndex]);

  const moveHighlight = useCallback(
    (delta: 1 | -1) => {
      shouldScrollRef.current = true;
      setHighlightedIndex((prev) => findNextEnabledIndex(prev, delta));
    },
    [findNextEnabledIndex],
  );

  const selectHighlighted = useCallback(() => {
    if (highlightedIndex >= 0 && !options[highlightedIndex]?.disabled) {
      onSelect(options[highlightedIndex].value);
      setIsOpen(false);
      triggerRef.current?.focus();
    }
  }, [highlightedIndex, options, onSelect]);

  function handleTriggerKeyDown(event: KeyboardEvent<HTMLButtonElement>) {
    if (disabled) return;

    if (event.key === 'ArrowDown') {
      event.preventDefault();
      if (!isOpen) {
        openMenu();
      } else {
        moveHighlight(1);
      }
      return;
    }

    if (event.key === 'ArrowUp') {
      event.preventDefault();
      if (!isOpen) {
        openMenu();
      } else {
        moveHighlight(-1);
      }
      return;
    }

    if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault();
      if (!isOpen) {
        openMenu();
      } else {
        selectHighlighted();
      }
      return;
    }

    if (event.key === 'Escape' && isOpen) {
      event.preventDefault();
      setIsOpen(false);
      return;
    }

    if (event.key === 'Tab' && isOpen) {
      setIsOpen(false);
    }
  }

  return {
    isOpen,
    highlightedIndex,
    setHighlightedIndex,
    menuPos,
    triggerRef,
    menuRef,
    toggleMenu,
    closeMenu,
    moveHighlight,
    selectHighlighted,
    handleTriggerKeyDown,
  };
}
