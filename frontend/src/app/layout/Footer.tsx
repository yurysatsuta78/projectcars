import { Link } from 'react-router-dom';
import { CarFront } from 'lucide-react';

export function Footer() {
  return (
    <footer className="mt-16 border-t border-white/10 bg-obsidian-950/90">
      <div className="mx-auto flex max-w-7xl flex-col gap-6 px-4 py-8 sm:flex-row sm:items-center sm:justify-between sm:px-6 lg:px-8">
        <div className="flex items-center gap-2.5">
          <div className="flex h-8 w-8 items-center justify-center rounded-lg border border-gold-400/30 bg-ember-500/15 text-gold-300">
            <CarFront className="h-4 w-4" />
          </div>
          <div>
            <p className="text-sm font-bold text-white">
              Project<span className="text-gold-gradient">Cars</span>
            </p>
            <p className="text-xs text-zinc-500">
              Площадка объявлений о продаже автомобилей · Цены в USD / BYN / RUB
            </p>
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-5 text-xs font-medium text-zinc-400">
          <Link to="/" className="transition-colors hover:text-gold-300">
            Каталог
          </Link>
          <Link to="/cars/new" className="transition-colors hover:text-gold-300">
            Продать авто
          </Link>
          <Link to="/favourites" className="transition-colors hover:text-gold-300">
            Избранное
          </Link>
          <Link to="/profile" className="transition-colors hover:text-gold-300">
            Кабинет
          </Link>
        </div>
      </div>
    </footer>
  );
}
