import { useState } from 'react';
import { motion } from 'motion/react';
import { cn } from '@/shared/lib/cn';
import { Skeleton } from '@/shared/ui';
import { useBrands } from '@/features/catalog/hooks/useCatalogQueries';
import type { Brand } from '@/features/catalog/types/catalogTypes';

export interface BrandStripProps {
  selectedBrandId?: string;
  onSelectBrand: (brandId?: string) => void;
}

function BrandTile({
  brand,
  isSelected,
  onSelect,
}: {
  brand: Brand;
  isSelected: boolean;
  onSelect: () => void;
}) {
  const [imgFailed, setImgFailed] = useState(false);

  return (
    <motion.button
      type="button"
      whileHover={{ y: -2 }}
      whileTap={{ scale: 0.97 }}
      transition={{ duration: 0.15 }}
      onClick={onSelect}
      className={cn(
        'group flex min-w-[104px] shrink-0 cursor-pointer flex-col items-center gap-2 rounded-2xl border px-3.5 py-3 transition-colors duration-150',
        isSelected
          ? 'border-ember-500/80 bg-gradient-to-b from-ember-500/20 to-gold-400/10 shadow-lg shadow-ember-600/15'
          : 'border-white/8 bg-obsidian-900/80 hover:border-gold-400/35 hover:bg-obsidian-850',
      )}
    >
      <div className="flex h-10 w-10 items-center justify-center overflow-hidden rounded-xl bg-white/5 p-1.5">
        {brand.imageUrl && !imgFailed ? (
          <img
            src={brand.imageUrl}
            alt={brand.name}
            loading="lazy"
            onError={() => setImgFailed(true)}
            className="h-full w-full object-contain transition-transform duration-150 group-hover:scale-110"
          />
        ) : (
          <span className="text-sm font-extrabold text-gold-300">
            {brand.name.slice(0, 2).toUpperCase()}
          </span>
        )}
      </div>
      <span
        className={cn(
          'max-w-[92px] truncate text-xs font-semibold transition-colors',
          isSelected ? 'text-gold-300' : 'text-zinc-300 group-hover:text-white',
        )}
      >
        {brand.name}
      </span>
    </motion.button>
  );
}

export function BrandStrip({ selectedBrandId, onSelectBrand }: BrandStripProps) {
  const { data: brands, isPending } = useBrands();

  if (isPending) {
    return (
      <div className="flex gap-3 overflow-hidden pb-1">
        {Array.from({ length: 8 }).map((_, idx) => (
          <Skeleton key={idx} className="h-[88px] w-[104px] shrink-0 rounded-2xl" />
        ))}
      </div>
    );
  }

  if (!brands || brands.length === 0) {
    return null;
  }

  return (
    <div className="space-y-2.5">
      <div className="flex items-center justify-between">
        <h2 className="text-xs font-bold tracking-widest text-zinc-400 uppercase">
          Быстрый выбор по марке
        </h2>
        {selectedBrandId && (
          <button
            type="button"
            onClick={() => onSelectBrand(undefined)}
            className="cursor-pointer text-xs font-semibold text-ember-400 transition-colors hover:text-gold-300"
          >
            Сбросить марку
          </button>
        )}
      </div>
      <div className="flex gap-2.5 overflow-x-auto pt-1 pb-2">
        {brands.map((brand) => (
          <BrandTile
            key={brand.id}
            brand={brand}
            isSelected={selectedBrandId === brand.id}
            onSelect={() =>
              onSelectBrand(selectedBrandId === brand.id ? undefined : brand.id)
            }
          />
        ))}
      </div>
    </div>
  );
}
