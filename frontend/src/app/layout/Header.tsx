import { useState } from 'react';
import { Link, NavLink, useNavigate } from 'react-router-dom';
import {
  CarFront,
  Heart,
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

export function Header() {
  const { user, isAuthenticated, isAdmin, logout } = useAuth();
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const navigate = useNavigate();
  const toast = useToast();

  async function handleLogout() {
    await logout();
    setMobileMenuOpen(false);
    toast.info('Вы вышли из аккаунта');
    navigate('/');
  }

  const navLinkClass = ({ isActive }: { isActive: boolean }) =>
    cn(
      'flex items-center gap-1.5 rounded-lg px-3 py-2 text-sm font-semibold transition-colors',
      isActive
        ? 'bg-ember-500/15 text-gold-300'
        : 'text-zinc-300 hover:bg-white/5 hover:text-white',
    );

  return (
    <>
      <header className="sticky top-0 z-40 border-b border-white/10 bg-obsidian-950/85 backdrop-blur-xl">
        <div className="mx-auto flex h-16 max-w-7xl items-center justify-between gap-4 px-4 sm:px-6 lg:px-8">
          <div className="flex items-center gap-6">
            <Link to="/" className="group flex items-center gap-2.5">
              <div className="flex h-9 w-9 items-center justify-center rounded-xl border border-gold-400/35 bg-gradient-to-br from-ember-500/25 to-gold-400/15 text-gold-300 transition-transform duration-150 group-hover:scale-105">
                <CarFront className="h-5 w-5" />
              </div>
              <div className="leading-none">
                <span className="text-lg font-extrabold tracking-tight text-white">
                  Project<span className="text-gold-gradient">Cars</span>
                </span>
                <span className="hidden text-[10px] font-semibold tracking-widest text-zinc-500 uppercase sm:block">
                  Auto Marketplace
                </span>
              </div>
            </Link>

            <nav className="hidden items-center gap-1 md:flex" aria-label="Основная навигация">
              <NavLink to="/" end className={navLinkClass}>
                Каталог
              </NavLink>
              {isAuthenticated && (
                <NavLink to="/favourites" className={navLinkClass}>
                  <Heart className="h-4 w-4 text-ember-400" />
                  Избранное
                </NavLink>
              )}
              {isAdmin && (
                <NavLink to="/admin" className={navLinkClass}>
                  <Shield className="h-4 w-4 text-gold-400" />
                  Админка
                </NavLink>
              )}
            </nav>
          </div>

          <div className="hidden items-center gap-3 md:flex">
            <CurrencySwitcher layoutId="header-currency" />

            <Link to="/cars/new">
              <Button size="sm" leftIcon={<PlusCircle className="h-4 w-4" />}>
                Подать объявление
              </Button>
            </Link>

            {isAuthenticated && user ? (
              <div className="flex items-center gap-1.5 border-l border-white/10 pl-3">
                <Link
                  to="/profile"
                  className="flex items-center gap-2 rounded-xl border border-white/10 bg-obsidian-900 px-3 py-1.5 text-sm font-semibold text-zinc-200 transition-colors hover:border-gold-400/40 hover:text-white"
                >
                  <span className="flex h-6 w-6 items-center justify-center rounded-full bg-ember-500/20 text-xs font-bold text-gold-300">
                    {user.name.slice(0, 1).toUpperCase()}
                  </span>
                  <span className="max-w-[110px] truncate">{user.name}</span>
                </Link>
                <Button
                  variant="ghost"
                  size="icon"
                  onClick={handleLogout}
                  aria-label="Выйти"
                  title="Выйти"
                  className="h-9 w-9 text-zinc-400 hover:text-red-300"
                >
                  <LogOut className="h-4 w-4" />
                </Button>
              </div>
            ) : (
              <div className="flex items-center gap-2 border-l border-white/10 pl-3">
                <Link to="/login">
                  <Button variant="ghost" size="sm">
                    Войти
                  </Button>
                </Link>
                <Link to="/register">
                  <Button variant="gold" size="sm">
                    Регистрация
                  </Button>
                </Link>
              </div>
            )}
          </div>

          <div className="flex items-center gap-2 md:hidden">
            <CurrencySwitcher layoutId="header-mobile-bar-currency" />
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
          <NavLink
            to="/"
            end
            onClick={() => setMobileMenuOpen(false)}
            className={navLinkClass}
          >
            Каталог автомобилей
          </NavLink>

          <NavLink
            to="/cars/new"
            onClick={() => setMobileMenuOpen(false)}
            className={navLinkClass}
          >
            <PlusCircle className="h-4 w-4 text-ember-400" />
            Подать объявление
          </NavLink>

          {isAuthenticated && (
            <>
              <NavLink
                to="/favourites"
                onClick={() => setMobileMenuOpen(false)}
                className={navLinkClass}
              >
                <Heart className="h-4 w-4 text-ember-400" />
                Избранное
              </NavLink>
              <NavLink
                to="/profile"
                onClick={() => setMobileMenuOpen(false)}
                className={navLinkClass}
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
              className={navLinkClass}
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
                  <Button variant="gold" className="w-full">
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
