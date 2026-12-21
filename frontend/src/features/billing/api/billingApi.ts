import { apiFetch } from '@/shared/api/httpClient';
import {
  billingOverviewSchema,
  checkoutWebhookResultSchema,
  pagedTransactionsSchema,
  paymentSessionSchema,
  type BillingOverview,
  type CheckoutWebhookResult,
  type PagedTransactions,
  type PaymentSession,
} from '@/features/billing/types/billingTypes';

export function fetchBillingOverview(signal?: AbortSignal): Promise<BillingOverview> {
  return apiFetch('/api/v1/billing/overview', {
    schema: billingOverviewSchema,
    signal,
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

export function createCheckoutSession(payload: {
  lotId: string;
  bidId?: string | null;
  role: 1 | 2; // 1 = Buyer, 2 = Seller
}): Promise<PaymentSession> {
  return apiFetch('/api/v1/billing/sessions', {
    method: 'POST',
    body: payload,
    schema: paymentSessionSchema,
  });
}

export function fetchCheckoutSession(
  sessionId: string,
  signal?: AbortSignal,
): Promise<PaymentSession> {
  return apiFetch(`/api/v1/billing/sessions/${sessionId}`, {
    schema: paymentSessionSchema,
    signal,
  });
}

export function submitCheckoutWebhook(payload: {
  sessionId: string;
  cancelled?: boolean;
  cardNumber?: string;
  expiry?: string;
  cvc?: string;
  cardHolder?: string;
}): Promise<CheckoutWebhookResult> {
  return apiFetch('/api/v1/billing/webhooks/payment', {
    method: 'POST',
    body: payload,
    schema: checkoutWebhookResultSchema,
  });
}
