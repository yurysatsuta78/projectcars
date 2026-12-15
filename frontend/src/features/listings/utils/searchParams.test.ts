import { describe, expect, it } from 'vitest';
import { CAR_SORT_BY } from '@/shared/config/carConstants';
import {
  countActiveFilters,
  parseSearchCriteriaFromUrl,
  serializeCriteriaToUrl,
} from '@/features/listings/utils/searchParams';

describe('searchParams serialization', () => {
  it('round-trips criteria through URLSearchParams cleanly', () => {
    const input = {
      brandId: '11111111-1111-1111-1111-111111111111',
      minPrice: 10000,
      maxPrice: 35000,
      minYear: 2018,
      transmissionType: 'Автомат',
      heatedSeats: true,
      sortBy: CAR_SORT_BY.PriceAsc,
      page: 2,
    };

    const params = serializeCriteriaToUrl(input);
    const parsed = parseSearchCriteriaFromUrl(params);

    expect(parsed.brandId).toBe(input.brandId);
    expect(parsed.minPrice).toBe(10000);
    expect(parsed.maxPrice).toBe(35000);
    expect(parsed.minYear).toBe(2018);
    expect(parsed.transmissionType).toBe('Автомат');
    expect(parsed.heatedSeats).toBe(true);
    expect(parsed.sortBy).toBe(CAR_SORT_BY.PriceAsc);
    expect(parsed.page).toBe(2);
    expect(countActiveFilters(parsed)).toBe(6);
  });

  it('defaults safely on empty or invalid URLSearchParams', () => {
    const parsed = parseSearchCriteriaFromUrl(new URLSearchParams('page=abc&minPrice=-5'));
    expect(parsed.page).toBe(1);
    expect(parsed.minPrice).toBeUndefined();
    expect(parsed.sortBy).toBe(CAR_SORT_BY.Newest);
    expect(countActiveFilters(parsed)).toBe(0);
  });
});
