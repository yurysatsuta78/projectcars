import { z } from 'zod';
import { DEFAULT_CAR_OPTIONS } from '@/shared/config/carConstants';
import { carOptionsSchema } from '@/features/listings/types/carTypes';

export const auctionStatusSchema = z.enum([
  'PendingSellerDeposit',
  'PendingModeration',
  'Rejected',
  'Scheduled',
  'Active',
  'NoBids',
  'ReserveNotMet',
  'PendingConfirmation',
  'Completed',
  'Cancelled',
  'CancelledByBuyer',
  'CancelledBySeller',
  'Disputed',
]);

export type AuctionStatus = z.infer<typeof auctionStatusSchema>;

export const auctionLotSummarySchema = z.object({
  id: z.string().uuid(),
  title: z.string(),
  brandName: z.string(),
  modelName: z.string(),
  generationName: z.string(),
  cityName: z.string(),
  regionName: z.string(),
  prodYear: z.number(),
  mileage: z.number(),
  mainImageUrl: z.string().nullable(),
  startPrice: z.number(),
  currentPrice: z.number(),
  bidStep: z.number(),
  depositAmount: z.number(),
  hasReserve: z.boolean(),
  isReserveMet: z.boolean(),
  bidCount: z.number(),
  status: auctionStatusSchema,
  hasVin: z.boolean(),
  isVinVerified: z.boolean(),
  startsAtUtc: z.string(),
  endsAtUtc: z.string(),
  createdAtUtc: z.string(),
  sellerId: z.string().uuid(),
  sellerShortName: z.string(),
  currentWinnerId: z.string().uuid().nullable(),
  currentWinnerShortName: z.string().nullable(),
});

export type AuctionLotSummary = z.infer<typeof auctionLotSummarySchema>;

export const pagedAuctionLotsSchema = z.object({
  items: z.array(auctionLotSummarySchema),
  totalCount: z.number(),
  page: z.number(),
  pageSize: z.number(),
  totalPages: z.number(),
  hasNextPage: z.boolean(),
  hasPreviousPage: z.boolean(),
});

export type PagedAuctionLots = z.infer<typeof pagedAuctionLotsSchema>;

export const auctionLotImageSchema = z.object({
  id: z.string().uuid(),
  url: z.string(),
  sortOrder: z.number(),
  isMain: z.boolean(),
});

export const bidSchema = z.object({
  id: z.string().uuid(),
  bidderId: z.string().uuid(),
  bidderShortName: z.string(),
  amount: z.number(),
  status: z.enum(['PendingDeposit', 'Accepted', 'Rejected']),
  rejectionReason: z.string().nullable(),
  createdAtUtc: z.string(),
});

export type BidItem = z.infer<typeof bidSchema>;

export const lotQuestionSchema = z.object({
  id: z.string().uuid(),
  authorId: z.string().uuid(),
  authorShortName: z.string(),
  questionText: z.string(),
  answerText: z.string().nullable(),
  createdAtUtc: z.string(),
  answeredAtUtc: z.string().nullable(),
});

export type LotQuestion = z.infer<typeof lotQuestionSchema>;

export const auctionDisputeSchema = z.object({
  id: z.string().uuid(),
  openedByUserId: z.string().uuid(),
  openedByShortName: z.string(),
  reason: z.string(),
  evidenceImageUrls: z.array(z.string()),
  counterpartyResponse: z.string().nullable(),
  counterpartyEvidenceImageUrls: z.array(z.string()),
  counterpartyRespondedAtUtc: z.string().nullable(),
  status: z.enum(['Open', 'Resolved']),
  resolution: z.enum(['BuyerWins', 'SellerWins', 'MutualCancel']).nullable(),
  resolutionComment: z.string().nullable(),
  banDays: z.number().nullable(),
  createdAtUtc: z.string(),
  resolvedAtUtc: z.string().nullable(),
});

export type AuctionDispute = z.infer<typeof auctionDisputeSchema>;

export const contactInfoSchema = z.object({
  userId: z.string().uuid(),
  fullName: z.string(),
  phoneNumber: z.string(),
});

export type ContactInfo = z.infer<typeof contactInfoSchema>;

export const auctionLotDetailSchema = z.object({
  id: z.string().uuid(),
  title: z.string(),
  generationId: z.string().uuid(),
  brandName: z.string(),
  modelName: z.string(),
  generationName: z.string(),
  cityId: z.string().uuid(),
  cityName: z.string(),
  regionName: z.string(),
  prodYear: z.number(),
  mileage: z.number(),
  engineVolume: z.number(),
  enginePower: z.number(),
  engineType: z.string(),
  transmissionType: z.string(),
  driveTrain: z.string(),
  bodyType: z.string(),
  color: z.string(),
  interiorColor: z.string(),
  interiorMaterial: z.string(),
  carState: z.string(),
  registrationCountry: z.string(),
  description: z.string(),
  options: carOptionsSchema.optional().default(DEFAULT_CAR_OPTIONS),
  vin: z.string().nullable(),
  vinPlateImageUrl: z.string().nullable(),
  isVinVerified: z.boolean(),
  moderatedAtUtc: z.string().nullable(),
  moderationComment: z.string().nullable(),
  startPrice: z.number(),
  bidStep: z.number(),
  reservePrice: z.number().nullable(),
  hasReserve: z.boolean(),
  isReserveMet: z.boolean(),
  depositAmount: z.number(),
  currentPrice: z.number(),
  minimumNextBid: z.number(),
  bidCount: z.number(),
  durationHours: z.number(),
  startsAtUtc: z.string(),
  endsAtUtc: z.string(),
  reserveDecisionDeadlineUtc: z.string().nullable(),
  confirmationDeadlineUtc: z.string().nullable(),
  dealConfirmationCode: z.string().nullable(),
  sellerConfirmedAtUtc: z.string().nullable(),
  buyerConfirmedAtUtc: z.string().nullable(),
  status: auctionStatusSchema,
  createdAtUtc: z.string(),
  sellerId: z.string().uuid(),
  sellerShortName: z.string(),
  currentWinnerId: z.string().uuid().nullable(),
  currentWinnerShortName: z.string().nullable(),
  isCurrentUserSeller: z.boolean(),
  isCurrentUserWinner: z.boolean(),
  hasActiveDeposit: z.boolean(),
  sellerContact: contactInfoSchema.nullable(),
  winnerContact: contactInfoSchema.nullable(),
  images: z.array(auctionLotImageSchema),
  bids: z.array(bidSchema),
  questions: z.array(lotQuestionSchema),
  activeOrLatestDispute: auctionDisputeSchema.nullable(),
});

export type AuctionLotDetail = z.infer<typeof auctionLotDetailSchema>;

export const placeBidResponseSchema = z.object({
  bidId: z.string().uuid(),
  status: z.enum(['PendingDeposit', 'Accepted', 'Rejected']),
  amount: z.number(),
  currentPrice: z.number(),
  bidCount: z.number(),
  endsAtUtc: z.string(),
  antiSnipingTriggered: z.boolean(),
  message: z.string().nullable(),
});

export type PlaceBidResponse = z.infer<typeof placeBidResponseSchema>;

export const bannedUserSchema = z.object({
  userId: z.string().uuid(),
  fullName: z.string(),
  phoneNumber: z.string(),
  bannedUntilUtc: z.string(),
  banReason: z.string().nullable(),
});

export type BannedUser = z.infer<typeof bannedUserSchema>;

export interface BidPlacedNotification {
  lotId: string;
  bidId: string;
  bidderId: string;
  bidderShortName: string;
  amount: number;
  currentPrice: number;
  bidCount: number;
  isReserveMet: boolean;
  endsAtUtc: string;
  antiSnipingTriggered: boolean;
  createdAtUtc: string;
}

export interface BidRejectedNotification {
  lotId: string;
  bidId: string | null;
  amount: number;
  reasonCode: string;
  reason: string;
  depositKeptActive: boolean;
  occurredAtUtc: string;
}

export interface LotStatusChangedNotification {
  lotId: string;
  status: AuctionStatus;
  currentPrice: number;
  bidCount: number;
  currentWinnerId: string | null;
  endsAtUtc: string;
  occurredAtUtc: string;
}

export type AuctionFeedTab = 'active' | 'scheduled' | 'completed';

export interface AuctionLotsFilter {
  tab?: AuctionFeedTab | 'public' | 'all' | 'pending_moderation' | 'disputed';
  brandId?: string;
  modelId?: string;
  generationId?: string;
  regionId?: string;
  cityId?: string;
  minYear?: number;
  maxYear?: number;
  minCurrentPrice?: number;
  maxCurrentPrice?: number;
  maxMileage?: number;
  minEngineVolume?: number;
  maxEngineVolume?: number;
  transmissionType?: string;
  bodyType?: string;
  engineType?: string;
  driveTrain?: string;
  color?: string;
  carState?: string;
  options?: string[];
  noReserveOnly?: boolean;
  vinVerifiedOnly?: boolean;
  search?: string;
  sortBy?: 'ending_soon' | 'newest' | 'price_asc' | 'price_desc' | 'bids_desc';
  page?: number;
  pageSize?: number;
}

export const AUCTION_STATUS_META: Record<
  AuctionStatus,
  { label: string; variant: 'default' | 'orange' | 'gold' | 'success' | 'danger' | 'muted' }
> = {
  PendingSellerDeposit: { label: 'Заморозка задатка', variant: 'muted' },
  PendingModeration: { label: 'На модерации', variant: 'orange' },
  Rejected: { label: 'Отклонён', variant: 'danger' },
  Scheduled: { label: 'Скоро старт', variant: 'default' },
  Active: { label: 'Идут торги', variant: 'gold' },
  NoBids: { label: 'Без ставок', variant: 'muted' },
  ReserveNotMet: { label: 'Резерв не достигнут', variant: 'orange' },
  PendingConfirmation: { label: 'Ожидание сделки', variant: 'gold' },
  Completed: { label: 'Сделка завершена', variant: 'success' },
  Cancelled: { label: 'Отменён', variant: 'muted' },
  CancelledByBuyer: { label: 'Отказ покупателя', variant: 'danger' },
  CancelledBySeller: { label: 'Отказ продавца', variant: 'danger' },
  Disputed: { label: 'Открыт спор', variant: 'danger' },
};
