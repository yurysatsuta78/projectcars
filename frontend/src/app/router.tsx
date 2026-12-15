import { lazy, Suspense, type ReactNode } from 'react';
import { createBrowserRouter } from 'react-router-dom';
import { AppLayout } from '@/app/layout/AppLayout';
import { NotFoundPage } from '@/app/layout/NotFoundPage';
import { RouteFallback } from '@/app/layout/RouteFallback';
import { GuestOnly, RequireAdmin, RequireAuth } from '@/features/auth/components/AuthGuards';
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
const CreateCarPage = lazy(() =>
  import('@/features/listings/components/CreateCarPage').then((m) => ({
    default: m.CreateCarPage,
  })),
);
const EditCarPage = lazy(() =>
  import('@/features/listings/components/EditCarPage').then((m) => ({ default: m.EditCarPage })),
);
const FavouritesPage = lazy(() =>
  import('@/features/favourites/components/FavouritesPage').then((m) => ({
    default: m.FavouritesPage,
  })),
);
const ProfilePage = lazy(() =>
  import('@/features/profile/components/ProfilePage').then((m) => ({ default: m.ProfilePage })),
);
const AdminPage = lazy(() =>
  import('@/features/admin/components/AdminPage').then((m) => ({ default: m.AdminPage })),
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
        path: 'cars/new',
        element: <RequireAuth>{withSuspense(<CreateCarPage />)}</RequireAuth>,
      },
      {
        path: 'cars/:id',
        element: withSuspense(<CarDetailPage />),
      },
      {
        path: 'cars/:id/edit',
        element: <RequireAuth>{withSuspense(<EditCarPage />)}</RequireAuth>,
      },
      {
        path: 'favourites',
        element: <RequireAuth>{withSuspense(<FavouritesPage />)}</RequireAuth>,
      },
      {
        path: 'profile',
        element: <RequireAuth>{withSuspense(<ProfilePage />)}</RequireAuth>,
      },
      {
        path: 'admin',
        element: <RequireAdmin>{withSuspense(<AdminPage />)}</RequireAdmin>,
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
