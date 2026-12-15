import { useState } from 'react';
import { motion } from 'motion/react';
import { ChevronDown } from 'lucide-react';
import { CAR_OPTION_GROUPS, type CarOptionKey } from '@/shared/config/carConstants';
import { cn } from '@/shared/lib/cn';
import { Checkbox } from '@/shared/ui';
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

  function handleToggle(key: CarOptionKey, checked: boolean) {
    onChange({ [key]: checked ? true : undefined });
  }

  return (
    <div className="border-t border-white/8 pt-4">
      <button
        type="button"
        aria-expanded={expanded}
        onClick={() => setExpanded((prev) => !prev)}
        className="flex w-full cursor-pointer items-center justify-between text-xs font-bold tracking-wider text-gold-400/90 uppercase transition-colors hover:text-gold-300"
      >
        <span>Опции комплектации</span>
        <ChevronDown
          className={cn(
            'h-4 w-4 transition-transform duration-200',
            expanded && 'rotate-180',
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
            className="space-y-4 pt-4"
          >
            {CAR_OPTION_GROUPS.map((group) => (
              <div key={group.title} className="space-y-2">
                <p className="text-[11px] font-semibold text-zinc-400">{group.title}</p>
                <div className="space-y-2">
                  {group.items.map((item) => (
                    <Checkbox
                      key={item.key}
                      label={item.label}
                      checked={Boolean(criteria[item.key])}
                      onChange={(e) => handleToggle(item.key, e.target.checked)}
                    />
                  ))}
                </div>
              </div>
            ))}
          </motion.div>
        </div>
      </div>
    </div>
  );
}
