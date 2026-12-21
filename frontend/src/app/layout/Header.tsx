import { useState } from 'react';
import { Link, NavLink, useLocation, useNavigate } from 'react-router-dom';
import {
  Gavel,
  Heart,
  LayoutGrid,
  LogOut,
  Menu,
  PlusCircle,
  Shield,
  User as UserIcon,
} from 'lucide-react';
import { cn } from '@/shared/lib/cn';
import { Button, Drawer, useToast } from '@/shared/ui';
import { useAuth } from '@/features/auth/hooks/AuthContext';
import { CurrencySwitcher } from '@/app/layout/CurrencySwitcher';
import { ThemeSwitcher } from '@/app/layout/ThemeSwitcher';
import { prefetchRoute } from '@/app/routePrefetch';

export function Header() {
  const { user, isAuthenticated, isAdmin, logout } = useAuth();
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const location = useLocation();
  const navigate = useNavigate();
  const toast = useToast();
  const isAuctionsSection = location.pathname.startsWith('/auctions');

  async function handleLogout() {
    await logout();
    setMobileMenuOpen(false);
    toast.info('Вы вышли из аккаунта');
    navigate('/');
  }

  const navLinkClass = ({ isActive }: { isActive: boolean }) =>
    cn(
      'flex items-center gap-1.5 rounded-lg px-2.5 py-1.5 text-sm font-semibold transition-colors',
      isActive ? 'text-gold-400' : 'text-zinc-300 hover:text-white',
    );

  const mobileLinkClass = ({ isActive }: { isActive: boolean }) =>
    cn(
      'flex items-center gap-2 rounded-lg px-3 py-2 text-sm font-semibold transition-colors',
      isActive
        ? 'bg-ember-500/15 text-gold-300'
        : 'text-zinc-300 hover:bg-white/5 hover:text-white',
    );

  return (
    <>
      <header className="sticky top-0 z-40 border-b border-white/8 bg-obsidian-950/90 backdrop-blur-xl">
        <div className="mx-auto flex h-14 max-w-7xl items-center justify-between gap-2 px-3 sm:h-16 sm:gap-4 sm:px-6 lg:px-8">
          <div className="flex min-w-0 items-center gap-4 lg:gap-5">
            <Link to="/" className="group flex shrink-0 items-center transition-opacity hover:opacity-90">
              <div className="leading-none">
                <span className="text-[15px] font-extrabold tracking-tight text-white sm:text-[17px]">
                  Project<span className="text-gold-gradient">Cars</span>
                </span>
                <span className="mt-0.5 hidden text-[9px] font-semibold tracking-[0.18em] text-zinc-500 uppercase sm:block">
                  Auto Marketplace
                </span>
              </div>
            </Link>

            <nav className="hidden items-center gap-1 whitespace-nowrap md:flex" aria-label="Основная навигация">
              <NavLink to="/" end className={navLinkClass}>
                Каталог
              </NavLink>
              <NavLink
                to="/auctions"
                className={navLinkClass}
                onMouseEnter={() => prefetchRoute('auctions')}
                onFocus={() => prefetchRoute('auctions')}
              >
                Аукцион
              </NavLink>
              {isAuthenticated && (
                <NavLink
                  to="/favourites"
                  className={navLinkClass}
                  onMouseEnter={() => prefetchRoute('favourites')}
                  onFocus={() => prefetchRoute('favourites')}
                >
                  Избранное
                </NavLink>
              )}
              {isAdmin && (
                <NavLink
                  to="/admin"
                  className={navLinkClass}
                  onMouseEnter={() => prefetchRoute('admin')}
                  onFocus={() => prefetchRoute('admin')}
                >
                  Админка
                </NavLink>
              )}
            </nav>
          </div>

          <div className="hidden shrink-0 items-center gap-2 md:flex">
            <div className="hidden xl:block">
              <ThemeSwitcher />
            </div>
            <CurrencySwitcher />

            <Link
              to={isAuctionsSection ? '/auctions/new' : '/cars/new'}
              onMouseEnter={() => prefetchRoute(isAuctionsSection ? 'createAuction' : 'createCar')}
              onFocus={() => prefetchRoute(isAuctionsSection ? 'createAuction' : 'createCar')}
            >
              <Button size="sm" leftIcon={<PlusCircle className="h-3.5 w-3.5" />}>
                <span className="hidden xl:inline">
                  {isAuctionsSection ? 'Выставить на аукцион' : 'Подать объявление'}
                </span>
                <span className="xl:hidden">
                  {isAuctionsSection ? 'Выставить' : 'Подать'}
                </span>
              </Button>
            </Link>

            {isAuthenticated && user ? (
              <div className="flex items-center gap-1.5 border-l border-white/10 pl-3">
                <Link
                  to="/profile"
                  onMouseEnter={() => prefetchRoute('profile')}
                  onFocus={() => prefetchRoute('profile')}
                  className="flex items-center gap-2 rounded-lg border border-white/10 bg-obsidian-900 px-2.5 py-1.5 text-xs font-semibold text-zinc-200 transition-colors hover:border-gold-400/40 hover:text-white"
                >
                  <span className="flex h-5 w-5 items-center justify-center rounded-full bg-ember-500/20 text-[11px] font-bold text-gold-300">
                    {user.name.slice(0, 1).toUpperCase()}
                  </span>
                  <span className="max-w-[100px] truncate">{user.name}</span>
                </Link>
                <Button
                  variant="ghost"
                  size="icon"
                  onClick={handleLogout}
                  aria-label="Выйти"
                  title="Выйти"
                  className="h-8 w-8 text-zinc-400 hover:text-red-300"
                >
                  <LogOut className="h-4 w-4" />
                </Button>
              </div>
            ) : (
              <div className="flex items-center gap-2 pl-1">
                <Link
                  to="/login"
                  onMouseEnter={() => prefetchRoute('login')}
                  onFocus={() => prefetchRoute('login')}
                >
                  <Button variant="ghost" size="sm">
                    Войти
                  </Button>
                </Link>
                <Link
                  to="/register"
                  onMouseEnter={() => prefetchRoute('register')}
                  onFocus={() => prefetchRoute('register')}
                >
                  <Button variant="gold-outline" size="sm">
                    Регистрация
                  </Button>
                </Link>
              </div>
            )}
          </div>

          <div className="flex shrink-0 items-center gap-2.5 md:hidden">
            <div className="hidden min-[420px]:block">
              <CurrencySwitcher />
            </div>
            <Button
              variant="secondary"
              size="icon"
              aria-label="Открыть меню"
              onClick={() => setMobileMenuOpen(true)}
            >
              <Menu className="h-5 w-5" />
            </Button>
          </div>
        </div>
      </header>

      <Drawer
        open={mobileMenuOpen}
        onClose={() => setMobileMenuOpen(false)}
        title="Навигация"
        side="right"
      >
        <div className="flex flex-col gap-2">
          <div className="flex items-center justify-between rounded-xl border border-white/8 bg-obsidian-950/60 px-3 py-2">
            <span className="text-xs font-semibold text-zinc-400">Валюта</span>
            <CurrencySwitcher />
          </div>
          <div className="mb-2 space-y-2 rounded-xl border border-white/8 bg-obsidian-950/60 p-3">
            <span className="block text-xs font-semibold text-zinc-400">Тема оформления</span>
            <ThemeSwitcher variant="inline" />
          </div>

          <NavLink
            to="/"
            end
            onClick={() => setMobileMenuOpen(false)}
            className={mobileLinkClass}
          >
            <LayoutGrid className="h-4 w-4 text-gold-400" />
            Каталог автомобилей
          </NavLink>

          <NavLink
            to="/auctions"
            onClick={() => setMobileMenuOpen(false)}
            className={mobileLinkClass}
          >
            <Gavel className="h-4 w-4 text-gold-400" />
            Автоаукцион
          </NavLink>

          <NavLink
            to={isAuctionsSection ? '/auctions/new' : '/cars/new'}
            onClick={() => setMobileMenuOpen(false)}
            className={mobileLinkClass}
          >
            <PlusCircle className="h-4 w-4 text-ember-400" />
            {isAuctionsSection ? 'Выставить на аукцион' : 'Подать объявление'}
          </NavLink>

          {isAuthenticated && (
            <>
              <NavLink
                to="/favourites"
                onClick={() => setMobileMenuOpen(false)}
                className={mobileLinkClass}
              >
                <Heart className="h-4 w-4 text-ember-400" />
                Избранное
              </NavLink>
              <NavLink
                to="/profile"
                onClick={() => setMobileMenuOpen(false)}
                className={mobileLinkClass}
              >
                <UserIcon className="h-4 w-4 text-gold-400" />
                Личный кабинет ({user?.name})
              </NavLink>
            </>
          )}

          {isAdmin && (
            <NavLink
              to="/admin"
              onClick={() => setMobileMenuOpen(false)}
              className={mobileLinkClass}
            >
              <Shield className="h-4 w-4 text-gold-400" />
              Админ-панель
            </NavLink>
          )}

          <div className="mt-4 border-t border-white/10 pt-4">
            {isAuthenticated ? (
              <Button
                variant="danger"
                className="w-full"
                leftIcon={<LogOut className="h-4 w-4" />}
                onClick={handleLogout}
              >
                Выйти из аккаунта
              </Button>
            ) : (
              <div className="grid grid-cols-2 gap-2.5">
                <Link to="/login" onClick={() => setMobileMenuOpen(false)}>
                  <Button variant="secondary" className="w-full">
                    Войти
                  </Button>
                </Link>
                <Link to="/register" onClick={() => setMobileMenuOpen(false)}>
                  <Button variant="gold-outline" className="w-full">
                    Регистрация
                  </Button>
                </Link>
              </div>
            )}
          </div>
        </div>
      </Drawer>
    </>
  );
}
