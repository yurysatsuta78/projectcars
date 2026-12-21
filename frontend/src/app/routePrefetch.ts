const prefetched = new Set<string>();

export const routeLoaders = {
  login: () =>
    import('@/features/auth/components/LoginPage').then((m) => ({ default: m.LoginPage })),
  register: () =>
    import('@/features/auth/components/RegisterPage').then((m) => ({ default: m.RegisterPage })),
  carDetail: () =>
    import('@/features/listings/components/CarDetailPage').then((m) => ({
      default: m.CarDetailPage,
    })),
  createCar: () =>
    import('@/features/listings/components/CreateCarPage').then((m) => ({
      default: m.CreateCarPage,
    })),
  editCar: () =>
    import('@/features/listings/components/EditCarPage').then((m) => ({ default: m.EditCarPage })),
  favourites: () =>
    import('@/features/favourites/components/FavouritesPage').then((m) => ({
      default: m.FavouritesPage,
    })),
  profile: () =>
    import('@/features/profile/components/ProfilePage').then((m) => ({ default: m.ProfilePage })),
  admin: () =>
    import('@/features/admin/components/AdminPage').then((m) => ({ default: m.AdminPage })),
  auctions: () =>
    import('@/features/auctions/components/AuctionsPage').then((m) => ({ default: m.AuctionsPage })),
  auctionDetail: () =>
    import('@/features/auctions/components/AuctionDetailPage').then((m) => ({
      default: m.AuctionDetailPage,
    })),
  createAuction: () =>
    import('@/features/auctions/components/CreateAuctionLotPage').then((m) => ({
      default: m.CreateAuctionLotPage,
    })),
  hostedCheckout: () =>
    import('@/features/billing/components/HostedCheckoutPage').then((m) => ({
      default: m.HostedCheckoutPage,
    })),
} as const;

export type PrefetchableRoute = keyof typeof routeLoaders;

export function prefetchRoute(route: PrefetchableRoute): void {
  if (prefetched.has(route)) return;
  prefetched.add(route);
  void routeLoaders[route]();
}
