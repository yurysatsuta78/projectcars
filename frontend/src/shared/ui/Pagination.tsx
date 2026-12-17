import { ChevronLeft, ChevronRight } from 'lucide-react';
import { cn } from '@/shared/lib/cn';

export interface PaginationProps {
  page: number;
  totalPages: number;
  onPageChange: (nextPage: number) => void;
  className?: string;
}

function buildPageList(page: number, totalPages: number): Array<number | 'ellipsis'> {
  if (totalPages <= 7) {
    return Array.from({ length: totalPages }, (_, i) => i + 1);
  }

  const pages: Array<number | 'ellipsis'> = [1];
  const start = Math.max(2, page - 1);
  const end = Math.min(totalPages - 1, page + 1);

  if (start > 2) pages.push('ellipsis');
  for (let p = start; p <= end; p += 1) {
    pages.push(p);
  }
  if (end < totalPages - 1) pages.push('ellipsis');
  pages.push(totalPages);

  return pages;
}

export function Pagination({ page, totalPages, onPageChange, className }: PaginationProps) {
  if (totalPages <= 1) {
    return null;
  }

  const pages = buildPageList(page, totalPages);

  return (
    <nav
      aria-label="Навигация по страницам"
      className={cn('flex items-center justify-center gap-1.5', className)}
    >
      <button
        type="button"
        disabled={page <= 1}
        onClick={() => onPageChange(page - 1)}
        aria-label="Предыдущая страница"
        className="flex h-9 w-9 cursor-pointer items-center justify-center rounded-xl border border-white/10 bg-obsidian-900 text-zinc-300 transition-colors hover:border-gold-400/40 hover:text-white disabled:pointer-events-none disabled:opacity-40"
      >
        <ChevronLeft className="h-4 w-4" />
      </button>

      {pages.map((item, idx) =>
        item === 'ellipsis' ? (
          <span key={`ellipsis-${idx}`} className="px-2 text-sm text-zinc-500">
            …
          </span>
        ) : (
          <button
            key={item}
            type="button"
            onClick={() => onPageChange(item)}
            aria-current={item === page ? 'page' : undefined}
            className={cn(
              'flex h-9 min-w-9 cursor-pointer items-center justify-center rounded-xl border px-3 text-sm font-semibold transition-all',
              item === page
                ? 'border-gold-300/55 bg-gradient-to-b from-gold-300/24 to-gold-500/12 backdrop-blur-md text-gold-100 shadow-[inset_0_1px_0_rgba(255,248,220,0.3),0_6px_16px_-6px_rgba(217,155,38,0.45)]'
                : 'border-white/10 bg-white/[0.04] backdrop-blur-sm text-zinc-300 hover:border-gold-400/40 hover:bg-white/[0.08] hover:text-white',
            )}
          >
            {item}
          </button>
        ),
      )}

      <button
        type="button"
        disabled={page >= totalPages}
        onClick={() => onPageChange(page + 1)}
        aria-label="Следующая страница"
        className="flex h-9 w-9 cursor-pointer items-center justify-center rounded-xl border border-white/10 bg-obsidian-900 text-zinc-300 transition-colors hover:border-gold-400/40 hover:text-white disabled:pointer-events-none disabled:opacity-40"
      >
        <ChevronRight className="h-4 w-4" />
      </button>
    </nav>
  );
}
