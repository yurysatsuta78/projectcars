import { lazy, Suspense, type ReactNode } from 'react';
import { createBrowserRouter } from 'react-router-dom';
import { AppLayout } from '@/app/layout/AppLayout';
import { NotFoundPage } from '@/app/layout/NotFoundPage';
import { RouteFallback } from '@/app/layout/RouteFallback';
import { GuestOnly, RequireAuth } from '@/features/auth/components/AuthGuards';
import { CatalogPage } from '@/features/listings/components/CatalogPage';

const LoginPage = lazy(() =>
  import('@/features/auth/components/LoginPage').then((m) => ({ default: m.LoginPage })),
);
const RegisterPage = lazy(() =>
  import('@/features/auth/components/RegisterPage').then((m) => ({ default: m.RegisterPage })),
);
const CarDetailPage = lazy(() =>
  import('@/features/listings/components/CarDetailPage').then((m) => ({
    default: m.CarDetailPage,
  })),
);
const FavouritesPage = lazy(() =>
  import('@/features/favourites/components/FavouritesPage').then((m) => ({
    default: m.FavouritesPage,
  })),
);

function withSuspense(node: ReactNode) {
  return <Suspense fallback={<RouteFallback />}>{node}</Suspense>;
}

export const router = createBrowserRouter([
  {
    path: '/',
    element: <AppLayout />,
    children: [
      {
        index: true,
        element: <CatalogPage />,
      },
      {
        path: 'cars/:id',
        element: withSuspense(<CarDetailPage />),
      },
      {
        path: 'favourites',
        element: <RequireAuth>{withSuspense(<FavouritesPage />)}</RequireAuth>,
      },
      {
        path: 'login',
        element: <GuestOnly>{withSuspense(<LoginPage />)}</GuestOnly>,
      },
      {
        path: 'register',
        element: <GuestOnly>{withSuspense(<RegisterPage />)}</GuestOnly>,
      },
      {
        path: '*',
        element: <NotFoundPage />,
      },
    ],
  },
]);
