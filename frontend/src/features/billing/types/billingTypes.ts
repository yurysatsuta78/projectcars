import { z } from 'zod';

export const activeDepositHoldSchema = z.object({
  id: z.string().uuid(),
  lotId: z.string().uuid(),
  role: z.enum(['Buyer', 'Seller']),
  amount: z.number(),
  currency: z.string(),
  cardLast4: z.string().nullable(),
  createdAtUtc: z.string(),
});

export type ActiveDepositHold = z.infer<typeof activeDepositHoldSchema>;

export const billingOverviewSchema = z.object({
  userId: z.string().uuid(),
  totalFrozenAmount: z.number(),
  currency: z.string(),
  auctionBannedUntilUtc: z.string().nullable(),
  banReason: z.string().nullable(),
  isAuctionBanned: z.boolean(),
  activeHolds: z.array(activeDepositHoldSchema),
});

export type BillingOverview = z.infer<typeof billingOverviewSchema>;

export const paymentSessionSchema = z.object({
  sessionId: z.string().uuid(),
  lotId: z.string().uuid(),
  bidId: z.string().uuid().nullable(),
  role: z.enum(['Buyer', 'Seller']),
  amount: z.number(),
  currency: z.string(),
  status: z.enum(['Pending', 'Authorized', 'Declined', 'Cancelled', 'Expired']),
  checkoutUrl: z.string(),
  cardLast4: z.string().nullable(),
  failureReason: z.string().nullable(),
  expiresAtUtc: z.string(),
  createdAtUtc: z.string(),
  alreadyAuthorized: z.boolean().optional(),
  existingHoldId: z.string().uuid().nullable().optional(),
});

export type PaymentSession = z.infer<typeof paymentSessionSchema>;

export const checkoutWebhookResultSchema = z.object({
  sessionId: z.string().uuid(),
  lotId: z.string().uuid(),
  status: z.enum(['Pending', 'Authorized', 'Declined', 'Cancelled', 'Expired']),
  cardLast4: z.string().nullable(),
  message: z.string().nullable(),
});

export type CheckoutWebhookResult = z.infer<typeof checkoutWebhookResultSchema>;

export const transactionReceiptSchema = z.object({
  id: z.string().uuid(),
  lotId: z.string().uuid().nullable(),
  holdId: z.string().uuid().nullable(),
  type: z.enum(['Freeze', 'Release', 'Capture']),
  amount: z.number(),
  currency: z.string(),
  description: z.string(),
  cardLast4: z.string().nullable(),
  timestampUtc: z.string(),
});

export type TransactionReceipt = z.infer<typeof transactionReceiptSchema>;

export const pagedTransactionsSchema = z.object({
  items: z.array(transactionReceiptSchema),
  page: z.number(),
  pageSize: z.number(),
  totalCount: z.number(),
  totalPages: z.number(),
});

export type PagedTransactions = z.infer<typeof pagedTransactionsSchema>;

export const RECEIPT_TYPE_META: Record<
  TransactionReceipt['type'],
  { label: string; sign: '+' | '-'; badgeVariant: 'gold' | 'orange' | 'danger' }
> = {
  Freeze: { label: 'Холд на карте', sign: '-', badgeVariant: 'orange' },
  Release: { label: 'Возврат на карту', sign: '+', badgeVariant: 'gold' },
  Capture: { label: 'Списание с карты', sign: '-', badgeVariant: 'danger' },
};
