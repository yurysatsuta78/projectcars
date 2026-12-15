import { createContext, useContext } from 'react';
import { formatNumber } from '@/shared/lib/formatters';

export type CurrencyCode = 'USD' | 'BYN' | 'RUB';

export interface CurrencyConfig {
  code: CurrencyCode;
  symbol: string;
  label: string;
  rateFromUsd: number;
}

function parseEnvRate(raw: unknown, fallback: number): number {
  const num = Number(raw);
  return Number.isFinite(num) && num > 0 ? num : fallback;
}

const BYN_RATE = parseEnvRate(import.meta.env.VITE_RATE_BYN, 3.25);
const RUB_RATE = parseEnvRate(import.meta.env.VITE_RATE_RUB, 92);

export const CURRENCIES: Record<CurrencyCode, CurrencyConfig> = {
  USD: { code: 'USD', symbol: '$', label: 'USD', rateFromUsd: 1 },
  BYN: { code: 'BYN', symbol: 'Br', label: 'BYN', rateFromUsd: BYN_RATE },
  RUB: { code: 'RUB', symbol: '₽', label: 'RUB', rateFromUsd: RUB_RATE },
};

export const CURRENCY_LIST: ReadonlyArray<CurrencyConfig> = [
  CURRENCIES.USD,
  CURRENCIES.BYN,
  CURRENCIES.RUB,
];

export const CURRENCY_STORAGE_KEY = 'projectcars_currency';

export function convertFromUsd(usdAmount: number, currency: CurrencyCode): number {
  return usdAmount * CURRENCIES[currency].rateFromUsd;
}

export function convertToUsd(amount: number, currency: CurrencyCode): number {
  const rate = CURRENCIES[currency].rateFromUsd;
  return Math.round((amount / rate) * 100) / 100;
}

export function formatCurrencyValue(usdAmount: number, currency: CurrencyCode): string {
  const converted = convertFromUsd(usdAmount, currency);
  const formatted = formatNumber(converted);

  if (currency === 'USD') {
    return `$${formatted}`;
  }
  return `${formatted} ${CURRENCIES[currency].symbol}`;
}

export interface CurrencyContextValue {
  currency: CurrencyCode;
  setCurrency: (next: CurrencyCode) => void;
  formatPrice: (usdAmount: number, override?: CurrencyCode) => string;
  toUsd: (amount: number) => number;
  fromUsd: (usdAmount: number) => number;
  symbol: string;
}

export const CurrencyContext = createContext<CurrencyContextValue | null>(null);

export function useCurrency(): CurrencyContextValue {
  const ctx = useContext(CurrencyContext);
  if (!ctx) {
    throw new Error('useCurrency must be used inside CurrencyProvider');
  }
  return ctx;
}
