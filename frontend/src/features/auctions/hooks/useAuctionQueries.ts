import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  acceptHighestBid,
  answerAuctionQuestion,
  approveAuctionLot,
  askAuctionQuestion,
  cancelDeal,
  confirmDeal,
  confirmDealByCode,
  createAuctionLot,
  fetchAdminAuctionLots,
  fetchAuctionLotById,
  fetchAuctionLots,
  fetchBannedAuctionUsers,
  fetchMyAuctionBids,
  fetchMyAuctionLots,
  openAuctionDispute,
  placeAuctionBid,
  rejectAuctionLot,
  rejectHighestBid,
  resolveAuctionDispute,
  respondToAuctionDispute,
  updateUserAuctionBan,
} from '@/features/auctions/api/auctionsApi';
import type { AuctionLotsFilter } from '@/features/auctions/types/auctionTypes';
import { billingKeys } from '@/features/billing/hooks/useBillingQueries';

export const auctionKeys = {
  all: ['auctions'] as const,
  list: (filter: AuctionLotsFilter) => [...auctionKeys.all, 'list', filter] as const,
  myLots: (page: number) => [...auctionKeys.all, 'my-lots', page] as const,
  myBids: (page: number) => [...auctionKeys.all, 'my-bids', page] as const,
  detail: (id: string) => [...auctionKeys.all, 'detail', id] as const,
  adminList: (tab: string, page: number) => [...auctionKeys.all, 'admin', tab, page] as const,
  bannedUsers: () => [...auctionKeys.all, 'admin', 'banned-users'] as const,
};

export function useAuctionLots(filter: AuctionLotsFilter) {
  return useQuery({
    queryKey: auctionKeys.list(filter),
    queryFn: ({ signal }) => fetchAuctionLots(filter, signal),
  });
}

export function useMyAuctionLots(page = 1, enabled = true) {
  return useQuery({
    queryKey: auctionKeys.myLots(page),
    queryFn: ({ signal }) => fetchMyAuctionLots(page, 12, signal),
    enabled,
  });
}

export function useMyAuctionBids(page = 1, enabled = true) {
  return useQuery({
    queryKey: auctionKeys.myBids(page),
    queryFn: ({ signal }) => fetchMyAuctionBids(page, 12, signal),
    enabled,
  });
}

export function useAuctionLotDetail(id: string | undefined) {
  return useQuery({
    queryKey: auctionKeys.detail(id ?? ''),
    queryFn: ({ signal }) => fetchAuctionLotById(id!, signal),
    enabled: Boolean(id),
  });
}

export function useCreateAuctionLot() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (formData: FormData) => createAuctionLot(formData),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: auctionKeys.all });
      void queryClient.invalidateQueries({ queryKey: billingKeys.all });
    },
  });
}

export function usePlaceBid(lotId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (amount: number) => placeAuctionBid(lotId, amount),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: auctionKeys.detail(lotId) });
      void queryClient.invalidateQueries({ queryKey: billingKeys.overview() });
    },
  });
}

export function useAskQuestion(lotId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (questionText: string) => askAuctionQuestion(lotId, questionText),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: auctionKeys.detail(lotId) });
    },
  });
}

export function useAnswerQuestion(lotId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ questionId, answerText }: { questionId: string; answerText: string }) =>
      answerAuctionQuestion(lotId, questionId, answerText),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: auctionKeys.detail(lotId) });
    },
  });
}

export function usePostAuctionActions(lotId: string) {
  const queryClient = useQueryClient();
  const invalidate = () => {
    void queryClient.invalidateQueries({ queryKey: auctionKeys.detail(lotId) });
    void queryClient.invalidateQueries({ queryKey: billingKeys.all });
  };

  return {
    acceptHighestBid: useMutation({ mutationFn: () => acceptHighestBid(lotId), onSuccess: invalidate }),
    rejectHighestBid: useMutation({ mutationFn: () => rejectHighestBid(lotId), onSuccess: invalidate }),
    confirmByCode: useMutation({
      mutationFn: (code: string) => confirmDealByCode(lotId, code),
      onSuccess: invalidate,
    }),
    confirmDeal: useMutation({ mutationFn: () => confirmDeal(lotId), onSuccess: invalidate }),
    cancelDeal: useMutation({
      mutationFn: (reason?: string) => cancelDeal(lotId, reason),
      onSuccess: invalidate,
    }),
    openDispute: useMutation({
      mutationFn: (formData: FormData) => openAuctionDispute(lotId, formData),
      onSuccess: invalidate,
    }),
    respondDispute: useMutation({
      mutationFn: (formData: FormData) => respondToAuctionDispute(lotId, formData),
      onSuccess: invalidate,
    }),
  };
}

export function useAdminAuctionLots(tab: 'pending_moderation' | 'disputed' | 'all', page = 1) {
  return useQuery({
    queryKey: auctionKeys.adminList(tab, page),
    queryFn: ({ signal }) => fetchAdminAuctionLots(tab, page, 20, signal),
  });
}

export function useBannedAuctionUsers() {
  return useQuery({
    queryKey: auctionKeys.bannedUsers(),
    queryFn: ({ signal }) => fetchBannedAuctionUsers(signal),
  });
}

export function useAdminAuctionMutations() {
  const queryClient = useQueryClient();
  const invalidate = () => {
    void queryClient.invalidateQueries({ queryKey: auctionKeys.all });
  };

  return {
    approveLot: useMutation({
      mutationFn: ({
        lotId,
        ...payload
      }: {
        lotId: string;
        startImmediately: boolean;
        scheduledStartsAtUtc?: string | null;
        isVinVerified: boolean;
        comment?: string | null;
      }) => approveAuctionLot(lotId, payload),
      onSuccess: invalidate,
    }),
    rejectLot: useMutation({
      mutationFn: ({ lotId, reason }: { lotId: string; reason: string }) => rejectAuctionLot(lotId, reason),
      onSuccess: invalidate,
    }),
    resolveDispute: useMutation({
      mutationFn: ({
        lotId,
        ...payload
      }: {
        lotId: string;
        resolution: 1 | 2 | 3;
        comment: string;
        banDays?: number | null;
      }) => resolveAuctionDispute(lotId, payload),
      onSuccess: invalidate,
    }),
    updateBan: useMutation({
      mutationFn: ({
        userId,
        bannedUntilUtc,
        reason,
      }: {
        userId: string;
        bannedUntilUtc: string | null;
        reason?: string | null;
      }) => updateUserAuctionBan(userId, { bannedUntilUtc, reason }),
      onSuccess: invalidate,
    }),
  };
}
