import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  demoTopUpWallet,
  fetchBillingTransactions,
  fetchWallet,
} from '@/features/billing/api/billingApi';

export const billingKeys = {
  all: ['billing'] as const,
  wallet: () => [...billingKeys.all, 'wallet'] as const,
  transactions: (page: number, pageSize: number) =>
    [...billingKeys.all, 'transactions', page, pageSize] as const,
};

export function useWallet(enabled = true) {
  return useQuery({
    queryKey: billingKeys.wallet(),
    queryFn: ({ signal }) => fetchWallet(signal),
    enabled,
  });
}

export function useDemoTopUp() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (amount: number) => demoTopUpWallet(amount),
    onSuccess: (updatedWallet) => {
      queryClient.setQueryData(billingKeys.wallet(), updatedWallet);
      void queryClient.invalidateQueries({ queryKey: billingKeys.all });
    },
  });
}

export function useBillingTransactions(page = 1, pageSize = 15, enabled = true) {
  return useQuery({
    queryKey: billingKeys.transactions(page, pageSize),
    queryFn: ({ signal }) => fetchBillingTransactions(page, pageSize, signal),
    enabled,
  });
}
