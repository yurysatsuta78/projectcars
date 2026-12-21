import { z } from 'zod';
import { apiFetch } from '@/shared/api/httpClient';
import {
  auctionLotDetailSchema,
  bannedUserSchema,
  lotQuestionSchema,
  pagedAuctionLotsSchema,
  placeBidResponseSchema,
  type AuctionLotDetail,
  type AuctionLotsFilter,
  type BannedUser,
  type LotQuestion,
  type PagedAuctionLots,
  type PlaceBidResponse,
} from '@/features/auctions/types/auctionTypes';

function buildQuery(filter: AuctionLotsFilter): string {
  const params = new URLSearchParams();
  if (filter.tab) params.set('tab', filter.tab);
  if (filter.brandId) params.set('brandId', filter.brandId);
  if (filter.modelId) params.set('modelId', filter.modelId);
  if (filter.generationId) params.set('generationId', filter.generationId);
  if (filter.regionId) params.set('regionId', filter.regionId);
  if (filter.cityId) params.set('cityId', filter.cityId);
  if (filter.minYear !== undefined) params.set('minYear', String(filter.minYear));
  if (filter.maxYear !== undefined) params.set('maxYear', String(filter.maxYear));
  if (filter.minCurrentPrice !== undefined) params.set('minCurrentPrice', String(filter.minCurrentPrice));
  if (filter.maxCurrentPrice !== undefined) params.set('maxCurrentPrice', String(filter.maxCurrentPrice));
  if (filter.maxMileage !== undefined) params.set('maxMileage', String(filter.maxMileage));
  if (filter.minEngineVolume !== undefined) params.set('minEngineVolume', String(filter.minEngineVolume));
  if (filter.maxEngineVolume !== undefined) params.set('maxEngineVolume', String(filter.maxEngineVolume));
  if (filter.transmissionType) params.set('transmissionType', filter.transmissionType);
  if (filter.bodyType) params.set('bodyType', filter.bodyType);
  if (filter.engineType) params.set('engineType', filter.engineType);
  if (filter.driveTrain) params.set('driveTrain', filter.driveTrain);
  if (filter.color) params.set('color', filter.color);
  if (filter.carState) params.set('carState', filter.carState);
  if (filter.options && filter.options.length > 0) params.set('options', filter.options.join(','));
  if (filter.noReserveOnly) params.set('noReserveOnly', 'true');
  if (filter.vinVerifiedOnly) params.set('vinVerifiedOnly', 'true');
  if (filter.search?.trim()) params.set('search', filter.search.trim());
  if (filter.sortBy) params.set('sortBy', filter.sortBy);
  if (filter.page) params.set('page', String(filter.page));
  if (filter.pageSize) params.set('pageSize', String(filter.pageSize));
  const qs = params.toString();
  return qs ? `?${qs}` : '';
}

export function fetchAuctionLots(
  filter: AuctionLotsFilter,
  signal?: AbortSignal,
): Promise<PagedAuctionLots> {
  return apiFetch(`/api/v1/auctions${buildQuery(filter)}`, {
    schema: pagedAuctionLotsSchema,
    signal,
  });
}

export function fetchMyAuctionLots(page = 1, pageSize = 12, signal?: AbortSignal): Promise<PagedAuctionLots> {
  return apiFetch(`/api/v1/auctions/my-lots?page=${page}&pageSize=${pageSize}`, {
    schema: pagedAuctionLotsSchema,
    signal,
  });
}

export function fetchMyAuctionBids(page = 1, pageSize = 12, signal?: AbortSignal): Promise<PagedAuctionLots> {
  return apiFetch(`/api/v1/auctions/my-bids?page=${page}&pageSize=${pageSize}`, {
    schema: pagedAuctionLotsSchema,
    signal,
  });
}

export function fetchAuctionLotById(id: string, signal?: AbortSignal): Promise<AuctionLotDetail> {
  return apiFetch(`/api/v1/auctions/${id}`, {
    schema: auctionLotDetailSchema,
    signal,
  });
}

export function createAuctionLot(formData: FormData): Promise<string> {
  return apiFetch('/api/v1/auctions', {
    method: 'POST',
    body: formData,
    schema: z.string().uuid(),
  });
}

export function placeAuctionBid(lotId: string, amount: number): Promise<PlaceBidResponse> {
  return apiFetch(`/api/v1/auctions/${lotId}/bids`, {
    method: 'POST',
    body: { amount },
    schema: placeBidResponseSchema,
  });
}

export function askAuctionQuestion(lotId: string, questionText: string): Promise<LotQuestion> {
  return apiFetch(`/api/v1/auctions/${lotId}/questions`, {
    method: 'POST',
    body: { questionText },
    schema: lotQuestionSchema,
  });
}

export function answerAuctionQuestion(
  lotId: string,
  questionId: string,
  answerText: string,
): Promise<LotQuestion> {
  return apiFetch(`/api/v1/auctions/${lotId}/questions/${questionId}/answer`, {
    method: 'POST',
    body: { answerText },
    schema: lotQuestionSchema,
  });
}

export function acceptHighestBid(lotId: string): Promise<void> {
  return apiFetch(`/api/v1/auctions/${lotId}/accept-highest-bid`, { method: 'POST' });
}

export function rejectHighestBid(lotId: string): Promise<void> {
  return apiFetch(`/api/v1/auctions/${lotId}/reject-highest-bid`, { method: 'POST' });
}

export function confirmDealByCode(lotId: string, code: string): Promise<void> {
  return apiFetch(`/api/v1/auctions/${lotId}/confirm-by-code`, {
    method: 'POST',
    body: { code },
  });
}

export function confirmDeal(lotId: string): Promise<void> {
  return apiFetch(`/api/v1/auctions/${lotId}/confirm`, { method: 'POST' });
}

export function cancelDeal(lotId: string, reason?: string): Promise<void> {
  return apiFetch(`/api/v1/auctions/${lotId}/cancel`, {
    method: 'POST',
    body: { reason: reason ?? null },
  });
}

export function openAuctionDispute(lotId: string, formData: FormData): Promise<string> {
  return apiFetch(`/api/v1/auctions/${lotId}/dispute`, {
    method: 'POST',
    body: formData,
    schema: z.string().uuid(),
  });
}

export function respondToAuctionDispute(lotId: string, formData: FormData): Promise<void> {
  return apiFetch(`/api/v1/auctions/${lotId}/dispute/respond`, {
    method: 'POST',
    body: formData,
  });
}

// Admin API
export function fetchAdminAuctionLots(
  tab: 'pending_moderation' | 'disputed' | 'all',
  page = 1,
  pageSize = 20,
  signal?: AbortSignal,
): Promise<PagedAuctionLots> {
  return apiFetch(`/api/v1/admin/auctions?tab=${tab}&page=${page}&pageSize=${pageSize}`, {
    schema: pagedAuctionLotsSchema,
    signal,
  });
}

export function approveAuctionLot(
  lotId: string,
  payload: {
    startImmediately: boolean;
    scheduledStartsAtUtc?: string | null;
    isVinVerified: boolean;
    comment?: string | null;
  },
): Promise<void> {
  return apiFetch(`/api/v1/admin/auctions/${lotId}/approve`, {
    method: 'POST',
    body: payload,
  });
}

export function rejectAuctionLot(lotId: string, reason: string): Promise<void> {
  return apiFetch(`/api/v1/admin/auctions/${lotId}/reject`, {
    method: 'POST',
    body: { reason },
  });
}

export function resolveAuctionDispute(
  lotId: string,
  payload: {
    resolution: 1 | 2 | 3; // 1=BuyerWins, 2=SellerWins, 3=MutualCancel
    comment: string;
    banDays?: number | null;
  },
): Promise<void> {
  return apiFetch(`/api/v1/admin/auctions/${lotId}/resolve-dispute`, {
    method: 'POST',
    body: payload,
  });
}

export function fetchBannedAuctionUsers(signal?: AbortSignal): Promise<BannedUser[]> {
  return apiFetch('/api/v1/admin/auctions/banned-users', {
    schema: z.array(bannedUserSchema),
    signal,
  });
}

export function updateUserAuctionBan(
  userId: string,
  payload: { bannedUntilUtc: string | null; reason?: string | null },
): Promise<void> {
  return apiFetch(`/api/v1/admin/auctions/users/${userId}/ban`, {
    method: 'PUT',
    body: payload,
  });
}
