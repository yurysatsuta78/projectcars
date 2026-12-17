import { useMemo, useState } from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { ChevronUp, Plus, Search, X } from 'lucide-react';
import { cn } from '@/shared/lib/cn';
import { Skeleton } from '@/shared/ui';
import { useIsMobile } from '@/shared/hooks/useIsMobile';
import { HorizontalScrollRow } from '@/features/catalog/components/HorizontalScrollRow';

const EXPAND_EASE = [0.22, 1, 0.36, 1] as const;

export interface QuickChipItem {
  id: string;
  label: string;
  count?: number;
}

export interface QuickChipSectionProps {
  title: string;
  items: QuickChipItem[];
  selectedId?: string;
  isPending: boolean;
  emptyText: string;
  searchPlaceholder: string;
  clearSearchAriaLabel: string;
  expandLabel: string;
  emptySearchText: (query: string) => string;
  collapsedLimit: number;
  skeletonCount?: number;
  skeletonWidthClass?: string;
  onSelect: (id?: string) => void;
}

export function QuickChipSection({
  title,
  items,
  selectedId,
  isPending,
  emptyText,
  searchPlaceholder,
  clearSearchAriaLabel,
  expandLabel,
  emptySearchText,
  collapsedLimit,
  skeletonCount = 6,
  skeletonWidthClass = 'w-20',
  onSelect,
}: QuickChipSectionProps) {
  const [isExpanded, setIsExpanded] = useState(false);
  const [search, setSearch] = useState('');
  const isMobile = useIsMobile();

  const hasMore = items.length > collapsedLimit;
  const effectiveExpanded = isMobile || isExpanded;
  const showSearchControls = !isPending && (isMobile ? items.length > 3 : isExpanded && hasMore);
  const normalizedQuery = search.trim().toLowerCase();
  const isSearching = normalizedQuery.length > 0;

  const primaryItems = useMemo(() => {
    const top = items.slice(0, collapsedLimit);
    if (!effectiveExpanded && selectedId && !top.some((item) => item.id === selectedId)) {
      const selected = items.find((item) => item.id === selectedId);
      if (selected) {
        return [...top.slice(0, collapsedLimit - 1), selected];
      }
    }
    return top;
  }, [items, collapsedLimit, effectiveExpanded, selectedId]);

  const displayedItems = useMemo(() => {
    if (isSearching) {
      return items.filter((item) => item.label.toLowerCase().includes(normalizedQuery));
    }
    if (!effectiveExpanded && hasMore) {
      return primaryItems;
    }
    return items;
  }, [isSearching, items, normalizedQuery, effectiveExpanded, hasMore, primaryItems]);

  function handleCollapse() {
    setIsExpanded(false);
    setSearch('');
  }

  return (
    <div className="pt-5">
      <div className="space-y-3 border-t border-white/8 pt-4">
        <div className="flex min-h-8 flex-wrap items-center justify-between gap-2">
          <p className="text-xs font-semibold text-zinc-300">{title}</p>

          <AnimatePresence initial={false}>
            {showSearchControls && (
              <motion.div
                key="chip-search-controls"
                initial={{ opacity: 0, x: 10 }}
                animate={{ opacity: 1, x: 0 }}
                exit={{ opacity: 0, x: 10 }}
                transition={{ duration: 0.2, ease: EXPAND_EASE }}
                className="flex w-full items-center gap-2 sm:w-auto"
              >
                <div className="relative flex-1 sm:w-56 sm:flex-none">
                  <Search className="pointer-events-none absolute top-1/2 left-3 h-3.5 w-3.5 -translate-y-1/2 text-zinc-500" />
                  <input
                    type="text"
                    value={search}
                    onChange={(e) => setSearch(e.target.value)}
                    placeholder={searchPlaceholder}
                    className="h-8 w-full rounded-lg border border-white/10 bg-obsidian-950/90 pr-7 pl-8 text-xs text-white placeholder:text-zinc-500 focus:border-ember-500/70 focus:outline-none"
                  />
                  {search && (
                    <button
                      type="button"
                      onClick={() => setSearch('')}
                      aria-label={clearSearchAriaLabel}
                      className="absolute top-1/2 right-2 -translate-y-1/2 cursor-pointer text-zinc-500 hover:text-zinc-200"
                    >
                      <X className="h-3.5 w-3.5" />
                    </button>
                  )}
                </div>

                {!isMobile && isExpanded && hasMore && (
                  <button
                    type="button"
                    onClick={handleCollapse}
                    className="inline-flex h-8 shrink-0 cursor-pointer items-center gap-1 rounded-lg border border-white/10 bg-obsidian-950/75 px-2.5 text-xs font-semibold text-zinc-300 transition-colors hover:border-ember-500/50 hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ember-500/70"
                  >
                    <ChevronUp className="h-3.5 w-3.5 text-ember-400" />
                    Свернуть
                  </button>
                )}
              </motion.div>
            )}
          </AnimatePresence>
        </div>

        <div className="relative min-h-[30px]">
          {isPending ? (
            <div className="flex flex-nowrap items-center gap-2 overflow-x-auto pb-1 [scrollbar-width:none] [&::-webkit-scrollbar]:hidden sm:flex-wrap sm:overflow-visible sm:pb-0">
              {Array.from({ length: skeletonCount }).map((_, idx) => (
                <Skeleton key={idx} className={cn('h-7 shrink-0 rounded-full', skeletonWidthClass)} />
              ))}
            </div>
          ) : items.length === 0 ? (
            <p className="pt-1 text-xs text-zinc-500">{emptyText}</p>
          ) : (
            <>
              <HorizontalScrollRow className="flex-nowrap items-center gap-2 pb-1 sm:flex-wrap sm:pb-0">
                <AnimatePresence mode="popLayout" initial={false}>
                  {displayedItems.map((item) => {
                    const active = selectedId === item.id;
                    return (
                      <motion.button
                        key={item.id}
                        type="button"
                        layout="position"
                        initial={{ opacity: 0, scale: 0.86 }}
                        animate={{ opacity: 1, scale: 1 }}
                        exit={{ opacity: 0, scale: 0.82 }}
                        whileHover={{ y: -1 }}
                        whileTap={{ scale: 0.97 }}
                        transition={{
                          layout: { type: 'spring', stiffness: 460, damping: 34 },
                          opacity: { duration: 0.16 },
                          scale: { duration: 0.18, ease: EXPAND_EASE },
                        }}
                        onClick={() => onSelect(active ? undefined : item.id)}
                        aria-pressed={active}
                        className={cn(
                          'inline-flex shrink-0 cursor-pointer items-center gap-1.5 whitespace-nowrap rounded-full border px-2.5 py-1 text-[11px] font-semibold transition-colors duration-150 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ember-500/70 sm:px-3.5 sm:text-xs',
                          active
                            ? 'border-gold-300/60 bg-gradient-to-b from-gold-300/22 to-gold-500/12 backdrop-blur-sm text-gold-100 shadow-[inset_0_1px_0_rgba(255,248,220,0.24),0_0_14px_-4px_rgba(245,185,66,0.45)]'
                            : 'border-white/10 bg-obsidian-950/70 text-zinc-300 hover:border-white/25 hover:text-white',
                        )}
                      >
                        <span>{item.label}</span>
                        {item.count !== undefined && item.count > 0 && (
                          <span
                            className={cn(
                              'rounded-full px-1.5 py-0.2 text-[10px] font-bold tabular-nums',
                              active
                                ? 'bg-gold-400/25 text-gold-200'
                                : 'bg-white/8 text-zinc-400',
                            )}
                          >
                            {item.count}
                          </span>
                        )}
                      </motion.button>
                    );
                  })}

                  {!isMobile && hasMore && !isExpanded && !isSearching && (
                    <motion.button
                      key="expand-all-chips"
                      type="button"
                      layout="position"
                      initial={{ opacity: 0, scale: 0.88 }}
                      animate={{ opacity: 1, scale: 1 }}
                      exit={{ opacity: 0, scale: 0.85 }}
                      whileHover={{ y: -1 }}
                      whileTap={{ scale: 0.97 }}
                      transition={{ duration: 0.16, ease: EXPAND_EASE }}
                      onClick={() => setIsExpanded(true)}
                      className="inline-flex shrink-0 cursor-pointer items-center gap-1 whitespace-nowrap rounded-full border border-dashed border-white/15 bg-obsidian-950/40 px-3 py-1 text-[11px] font-semibold text-zinc-400 transition-colors hover:border-ember-400/50 hover:bg-obsidian-850/70 hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ember-500/70 sm:px-3.5 sm:text-xs"
                    >
                      <Plus className="h-3.5 w-3.5" />
                      {expandLabel}
                    </motion.button>
                  )}
                </AnimatePresence>
              </HorizontalScrollRow>

              <AnimatePresence initial={false}>
                {isSearching && displayedItems.length === 0 && (
                  <motion.div
                    key="chip-filtered-empty"
                    initial={{ opacity: 0, y: 4 }}
                    animate={{ opacity: 1, y: 0 }}
                    exit={{ opacity: 0, y: -4 }}
                    transition={{ duration: 0.16, ease: EXPAND_EASE }}
                    className="pointer-events-none absolute inset-0 flex items-center justify-center"
                  >
                    <p className="text-center text-xs text-zinc-500">{emptySearchText(search)}</p>
                  </motion.div>
                )}
              </AnimatePresence>
            </>
          )}
        </div>
      </div>
    </div>
  );
}
