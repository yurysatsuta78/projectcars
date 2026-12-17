import { useState } from 'react';
import { motion } from 'motion/react';
import { ChevronDown } from 'lucide-react';
import { CAR_OPTION_GROUPS, type CarOptionKey } from '@/shared/config/carConstants';
import { cn } from '@/shared/lib/cn';
import type { CarSearchCriteria } from '@/features/listings/types/carTypes';

export interface OptionsFiltersAccordionProps {
  criteria: CarSearchCriteria;
  onChange: (patch: Partial<CarSearchCriteria>) => void;
}

export function OptionsFiltersAccordion({
  criteria,
  onChange,
}: OptionsFiltersAccordionProps) {
  const [expanded, setExpanded] = useState(false);

  const selectedCount = CAR_OPTION_GROUPS.reduce(
    (sum, group) => sum + group.items.filter((item) => Boolean(criteria[item.key])).length,
    0,
  );

  function handleToggle(key: CarOptionKey) {
    onChange({ [key]: criteria[key] ? undefined : true });
  }

  return (
    <div className="border-t border-white/8 pt-3">
      <button
        type="button"
        aria-expanded={expanded}
        onClick={() => setExpanded((prev) => !prev)}
        className="flex w-full cursor-pointer items-center justify-between py-1 text-xs font-semibold text-zinc-300 transition-colors hover:text-white"
      >
        <span className="flex items-center gap-1.5">
          <span>Опции комплектации</span>
          {selectedCount > 0 && (
            <span className="rounded-full bg-gold-400/20 px-1.5 py-0.5 text-[10px] font-bold text-gold-300">
              {selectedCount}
            </span>
          )}
        </span>
        <ChevronDown
          className={cn(
            'h-4 w-4 text-zinc-500 transition-transform duration-200',
            expanded && 'rotate-180 text-ember-400',
          )}
        />
      </button>

      <div
        className={cn(
          'grid transition-[grid-template-rows] duration-250 ease-out',
          expanded ? 'grid-rows-[1fr]' : 'grid-rows-[0fr]',
        )}
      >
        <div className="overflow-hidden">
          <motion.div
            initial={false}
            animate={{ opacity: expanded ? 1 : 0, y: expanded ? 0 : -4 }}
            transition={{ duration: 0.2 }}
            className="space-y-3 pt-3"
          >
            {CAR_OPTION_GROUPS.map((group) => (
              <div key={group.title} className="space-y-1.5">
                <p className="text-[11px] font-semibold text-zinc-400">{group.title}</p>
                <div className="flex flex-wrap gap-1.5">
                  {group.items.map((item) => {
                    const active = Boolean(criteria[item.key]);
                    return (
                      <button
                        key={item.key}
                        type="button"
                        aria-pressed={active}
                        onClick={() => handleToggle(item.key)}
                        className={cn(
                          'cursor-pointer rounded-md border px-2 py-1 text-[11px] font-medium transition-colors',
                          active
                            ? 'border-ember-500/80 bg-ember-500/15 text-gold-200'
                            : 'border-white/10 bg-obsidian-950/70 text-zinc-300 hover:border-white/25 hover:text-white',
                        )}
                      >
                        {item.label}
                      </button>
                    );
                  })}
                </div>
              </div>
            ))}
          </motion.div>
        </div>
      </div>
    </div>
  );
}
