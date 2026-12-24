import { useEffect, useState } from 'react';
import {
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr';
import { useQueryClient } from '@tanstack/react-query';
import { useToast } from '@/shared/ui';
import { auctionKeys } from '@/features/auctions/hooks/useAuctionQueries';
import { billingKeys } from '@/features/billing/hooks/useBillingQueries';
import type {
  AuctionLotDetail,
  BidPlacedNotification,
  BidRejectedNotification,
  LotQuestion,
  LotStatusChangedNotification,
} from '@/features/auctions/types/auctionTypes';

export interface UseAuctionHubOptions {
  lotId?: string;
  joinFeed?: boolean;
}

export function useAuctionHub({ lotId, joinFeed = false }: UseAuctionHubOptions) {
  const queryClient = useQueryClient();
  const toast = useToast();
  const [connected, setConnected] = useState(false);

  useEffect(() => {
    const connection = new HubConnectionBuilder()
      .withUrl('/hubs/auctions', { withCredentials: true })
      .withAutomaticReconnect([0, 2000, 5000, 10000])
      .configureLogging(LogLevel.Error)
      .build();

    let isMounted = true;
    let started = false;

    async function subscribeGroups() {
      if (connection.state !== HubConnectionState.Connected) return;
      if (joinFeed) {
        await connection.invoke('JoinFeed').catch(() => undefined);
      }
      if (lotId) {
        await connection.invoke('JoinLot', lotId).catch(() => undefined);
      }
    }

    connection.on('BidPlaced', (payload: BidPlacedNotification) => {
      queryClient.setQueryData<AuctionLotDetail>(auctionKeys.detail(payload.lotId), (prev) => {
        if (!prev) return prev;
        const alreadyExists = prev.bids.some((b) => b.id === payload.bidId);
        const updatedBids = alreadyExists
          ? prev.bids.map((b) =>
              b.id === payload.bidId ? { ...b, status: 'Accepted' as const, rejectionReason: null } : b,
            )
          : [
              {
                id: payload.bidId,
                bidderId: payload.bidderId,
                bidderShortName: payload.bidderShortName,
                amount: payload.amount,
                status: 'Accepted' as const,
                rejectionReason: null,
                createdAtUtc: payload.createdAtUtc,
              },
              ...prev.bids,
            ];

        return {
          ...prev,
          currentPrice: payload.currentPrice,
          minimumNextBid: payload.currentPrice + prev.bidStep,
          bidCount: payload.bidCount,
          isReserveMet: payload.isReserveMet,
          endsAtUtc: payload.endsAtUtc,
          currentWinnerId: payload.bidderId,
          currentWinnerShortName: payload.bidderShortName,
          bids: updatedBids.slice(0, 50),
        };
      });

      if (joinFeed) {
        void queryClient.invalidateQueries({ queryKey: [...auctionKeys.all, 'list'] });
      }
    });

    connection.on('BidRejected', (payload: BidRejectedNotification) => {
      toast.error(
        payload.depositKeptActive ? 'Ставка перебита, задаток активен' : 'Ставка отклонена',
        payload.reason,
      );
      void queryClient.invalidateQueries({ queryKey: auctionKeys.detail(payload.lotId) });
      void queryClient.invalidateQueries({ queryKey: billingKeys.overview() });
    });

    connection.on('LotStatusChanged', (payload: LotStatusChangedNotification) => {
      void queryClient.invalidateQueries({ queryKey: auctionKeys.detail(payload.lotId) });
      if (joinFeed) {
        void queryClient.invalidateQueries({ queryKey: [...auctionKeys.all, 'list'] });
      }
      void queryClient.invalidateQueries({ queryKey: billingKeys.overview() });
    });

    connection.on('QuestionUpdated', (question: LotQuestion) => {
      if (!lotId) return;
      queryClient.setQueryData<AuctionLotDetail>(auctionKeys.detail(lotId), (prev) => {
        if (!prev) return prev;
        const exists = prev.questions.some((q) => q.id === question.id);
        return {
          ...prev,
          questions: exists
            ? prev.questions.map((q) => (q.id === question.id ? question : q))
            : [question, ...prev.questions],
        };
      });
    });

    connection.onreconnected(() => {
      if (!isMounted) return;
      setConnected(true);
      void subscribeGroups();
    });

    connection.onclose(() => {
      if (isMounted) setConnected(false);
    });

    const startTimer = window.setTimeout(() => {
      if (!isMounted) return;
      started = true;
      connection
        .start()
        .then(() => {
          if (!isMounted) {
            void connection.stop();
            return;
          }
          setConnected(true);
          void subscribeGroups();
        })
        .catch(() => {
          if (isMounted) setConnected(false);
        });
    }, 0);

    return () => {
      isMounted = false;
      window.clearTimeout(startTimer);
      if (started) {
        void connection.stop();
      }
    };
  }, [lotId, joinFeed, queryClient, toast]);

  return { connected };
}
