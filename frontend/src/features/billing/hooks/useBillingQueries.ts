import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  createCheckoutSession,
  fetchBillingOverview,
  fetchBillingTransactions,
  fetchCheckoutSession,
  submitCheckoutWebhook,
} from '@/features/billing/api/billingApi';

export const billingKeys = {
  all: ['billing'] as const,
  overview: () => [...billingKeys.all, 'overview'] as const,
  session: (id: string) => [...billingKeys.all, 'session', id] as const,
  transactions: (page: number, pageSize: number) =>
    [...billingKeys.all, 'transactions', page, pageSize] as const,
};

export function useBillingOverview(enabled = true) {
  return useQuery({
    queryKey: billingKeys.overview(),
    queryFn: ({ signal }) => fetchBillingOverview(signal),
    enabled,
  });
}

export function useBillingTransactions(page = 1, pageSize = 15, enabled = true) {
  return useQuery({
    queryKey: billingKeys.transactions(page, pageSize),
    queryFn: ({ signal }) => fetchBillingTransactions(page, pageSize, signal),
    enabled,
  });
}

export function useCheckoutSession(sessionId: string | undefined) {
  return useQuery({
    queryKey: billingKeys.session(sessionId ?? ''),
    queryFn: ({ signal }) => fetchCheckoutSession(sessionId!, signal),
    enabled: Boolean(sessionId),
  });
}

export function useCreateCheckoutSession() {
  return useMutation({
    mutationFn: (payload: { lotId: string; bidId?: string | null; role: 1 | 2 }) =>
      createCheckoutSession(payload),
  });
}

export function useSubmitCheckoutWebhook() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: submitCheckoutWebhook,
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: billingKeys.all });
    },
  });
}
