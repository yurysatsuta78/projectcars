import { Outlet, ScrollRestoration } from 'react-router-dom';
import { Footer } from '@/app/layout/Footer';
import { Header } from '@/app/layout/Header';
import { ScrollToTopButton } from '@/app/layout/ScrollToTopButton';

export function AppLayout() {
  return (
    <div className="relative flex min-h-screen flex-col">
      <div aria-hidden="true" className="app-ambient-bg pointer-events-none fixed inset-0 -z-10" />
      <Header />
      <main className="mx-auto w-full max-w-7xl flex-1 px-4 py-6 sm:px-6 lg:px-8">
        <Outlet />
      </main>
      <Footer />
      <ScrollToTopButton />
      <ScrollRestoration />
    </div>
  );
}
