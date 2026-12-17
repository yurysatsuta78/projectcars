import { describe, expect, it } from 'vitest';
import {
  convertFromUsd,
  convertToUsd,
  formatCurrencyValue,
} from '@/shared/config/currency';

describe('currency conversion and formatting', () => {
  it('converts USD to BYN and RUB and back consistently', () => {
    expect(convertFromUsd(1000, 'USD')).toBe(1000);
    expect(convertFromUsd(1000, 'BYN')).toBe(3250);
    expect(convertFromUsd(1000, 'RUB')).toBe(92000);

    expect(convertToUsd(3250, 'BYN')).toBe(1000);
    expect(convertToUsd(92000, 'RUB')).toBe(1000);
  });

  it('formats currency values with proper symbols', () => {
    expect(formatCurrencyValue(25000, 'USD')).toMatch(/^\$25\s000$/);
    expect(formatCurrencyValue(1000, 'BYN')).toMatch(/^3\s250 Br$/);
    expect(formatCurrencyValue(1000, 'RUB')).toMatch(/^92\s000 ₽$/);
  });
});
