import { apiFetch } from '@/shared/api/httpClient';
import {
  pagedTransactionsSchema,
  walletSchema,
  type PagedTransactions,
  type Wallet,
} from '@/features/billing/types/billingTypes';

export function fetchWallet(signal?: AbortSignal): Promise<Wallet> {
  return apiFetch('/api/v1/billing/wallet', {
    schema: walletSchema,
    signal,
  });
}

export function demoTopUpWallet(amount: number): Promise<Wallet> {
  return apiFetch('/api/v1/billing/wallet/demo-topup', {
    method: 'POST',
    body: { amount },
    schema: walletSchema,
  });
}

export function fetchBillingTransactions(
  page = 1,
  pageSize = 15,
  signal?: AbortSignal,
): Promise<PagedTransactions> {
  return apiFetch(`/api/v1/billing/transactions?page=${page}&pageSize=${pageSize}`, {
    schema: pagedTransactionsSchema,
    signal,
  });
}
