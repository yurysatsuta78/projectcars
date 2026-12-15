import { describe, expect, it } from 'vitest';
import {
  formatEngineVolume,
  formatMileage,
  formatPhoneDisplay,
  normalizePhoneInput,
} from '@/shared/lib/formatters';

describe('formatters', () => {
  it('normalizes phone numbers while preserving optional leading plus', () => {
    expect(normalizePhoneInput('+375 (29) 123-45-67')).toBe('+375291234567');
    expect(normalizePhoneInput('8029 123 45 67')).toBe('80291234567');
  });

  it('formats Belarusian and Russian phones nicely', () => {
    expect(formatPhoneDisplay('+375291234567')).toBe('+375 (29) 123-45-67');
    expect(formatPhoneDisplay('+79161234567')).toBe('+7 (916) 123-45-67');
  });

  it('formats mileage and electric/ice engine volume', () => {
    expect(formatMileage(124500)).toMatch(/^124\s500 км$/);
    expect(formatEngineVolume(2.0, 'Бензин')).toBe('2.0 л');
    expect(formatEngineVolume(0, 'Электро')).toBe('Электро');
  });
});
