import { useState, type ReactNode } from 'react';
import {
  convertFromUsd,
  convertToUsd,
  CURRENCIES,
  CURRENCY_STORAGE_KEY,
  CurrencyContext,
  formatCurrencyValue,
  type CurrencyCode,
  type CurrencyContextValue,
} from '@/shared/config/currencyContext';

function readStoredCurrency(): CurrencyCode {
  try {
    const raw = localStorage.getItem(CURRENCY_STORAGE_KEY);
    if (raw === 'USD' || raw === 'BYN' || raw === 'RUB') {
      return raw;
    }
  } catch {
    // localStorage may be unavailable
  }
  return 'USD';
}

export interface CurrencyProviderProps {
  children: ReactNode;
}

export function CurrencyProvider({ children }: CurrencyProviderProps) {
  const [currency, setCurrencyState] = useState<CurrencyCode>(readStoredCurrency);

  function setCurrency(next: CurrencyCode) {
    setCurrencyState(next);
    try {
      localStorage.setItem(CURRENCY_STORAGE_KEY, next);
    } catch {
      // Ignore storage errors
    }
  }

  const value: CurrencyContextValue = {
    currency,
    setCurrency,
    formatPrice: (usdAmount, override) => formatCurrencyValue(usdAmount, override ?? currency),
    toUsd: (amount) => convertToUsd(amount, currency),
    fromUsd: (usdAmount) => Math.round(convertFromUsd(usdAmount, currency)),
    symbol: CURRENCIES[currency].symbol,
  };

  return <CurrencyContext.Provider value={value}>{children}</CurrencyContext.Provider>;
}
