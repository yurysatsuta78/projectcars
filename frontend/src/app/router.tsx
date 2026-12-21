import { lazy, Suspense, type ReactNode } from 'react';
import { createBrowserRouter } from 'react-router-dom';
import { AppLayout } from '@/app/layout/AppLayout';
import { NotFoundPage } from '@/app/layout/NotFoundPage';
import { RouteFallback } from '@/app/layout/RouteFallback';
import { GuestOnly, RequireAdmin, RequireAuth } from '@/features/auth/components/AuthGuards';
import { CatalogPage } from '@/features/listings/components/CatalogPage';
import { routeLoaders } from '@/app/routePrefetch';

const LoginPage = lazy(routeLoaders.login);
const RegisterPage = lazy(routeLoaders.register);
const CarDetailPage = lazy(routeLoaders.carDetail);
const CreateCarPage = lazy(routeLoaders.createCar);
const EditCarPage = lazy(routeLoaders.editCar);
const FavouritesPage = lazy(routeLoaders.favourites);
const ProfilePage = lazy(routeLoaders.profile);
const AdminPage = lazy(routeLoaders.admin);
const AuctionsPage = lazy(routeLoaders.auctions);
const AuctionDetailPage = lazy(routeLoaders.auctionDetail);
const CreateAuctionLotPage = lazy(routeLoaders.createAuction);
const HostedCheckoutPage = lazy(routeLoaders.hostedCheckout);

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
        path: 'auctions',
        element: withSuspense(<AuctionsPage />),
      },
      {
        path: 'auctions/new',
        element: <RequireAuth>{withSuspense(<CreateAuctionLotPage />)}</RequireAuth>,
      },
      {
        path: 'auctions/:id',
        element: withSuspense(<AuctionDetailPage />),
      },
      {
        path: 'checkout/:sessionId',
        element: <RequireAuth>{withSuspense(<HostedCheckoutPage />)}</RequireAuth>,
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
