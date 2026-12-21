import { z } from 'zod';

export const walletSchema = z.object({
  userId: z.string().uuid(),
  availableBalance: z.number(),
  frozenBalance: z.number(),
  currency: z.string(),
  auctionBannedUntilUtc: z.string().nullable(),
  banReason: z.string().nullable(),
  isAuctionBanned: z.boolean(),
});

export type Wallet = z.infer<typeof walletSchema>;

export const transactionReceiptSchema = z.object({
  id: z.string().uuid(),
  lotId: z.string().uuid().nullable(),
  holdId: z.string().uuid().nullable(),
  type: z.enum(['TopUp', 'Freeze', 'Release', 'Capture']),
  amount: z.number(),
  currency: z.string(),
  description: z.string(),
  balanceAfterAvailable: z.number(),
  balanceAfterFrozen: z.number(),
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
  { label: string; sign: '+' | '-' | '•'; badgeVariant: 'success' | 'gold' | 'orange' | 'danger' }
> = {
  TopUp: { label: 'Пополнение', sign: '+', badgeVariant: 'success' },
  Freeze: { label: 'Заморозка задатка', sign: '-', badgeVariant: 'orange' },
  Release: { label: 'Возврат задатка', sign: '+', badgeVariant: 'gold' },
  Capture: { label: 'Списание задатка', sign: '-', badgeVariant: 'danger' },
};
