import { CAR_OPTION_GROUPS, CAR_SORT_BY, type CarOptionKey, type CarSortByValue } from '@/shared/config/carConstants';
import type { CarSearchCriteria } from '@/features/listings/types/carTypes';

const ALL_OPTION_KEYS: CarOptionKey[] = CAR_OPTION_GROUPS.flatMap((group) =>
  group.items.map((item) => item.key),
);

const NUMERIC_KEYS = [
  'minPrice',
  'maxPrice',
  'minEngineVolume',
  'maxEngineVolume',
  'minEnginePower',
  'maxEnginePower',
  'minMileage',
  'maxMileage',
  'minYear',
  'maxYear',
] as const;

const STRING_KEYS = [
  'transmissionType',
  'bodyType',
  'engineType',
  'driveTrain',
  'color',
  'interiorColor',
  'interiorMaterial',
  'carState',
  'registrationCountry',
  'searchText',
  'brandId',
  'modelId',
  'generationId',
  'regionId',
  'cityId',
] as const;

export const DEFAULT_PAGE_SIZE = 12;

export function parseSearchCriteriaFromUrl(params: URLSearchParams): CarSearchCriteria {
  const criteria: CarSearchCriteria = {
    page: Math.max(1, Number(params.get('page')) || 1),
    pageSize: DEFAULT_PAGE_SIZE,
    sortBy: parseSortBy(params.get('sortBy')),
  };

  for (const key of NUMERIC_KEYS) {
    const raw = params.get(key);
    if (raw !== null && raw.trim() !== '') {
      const parsed = Number(raw);
      if (Number.isFinite(parsed) && parsed >= 0) {
        criteria[key] = parsed;
      }
    }
  }

  for (const key of STRING_KEYS) {
    const raw = params.get(key);
    if (raw && raw.trim() !== '') {
      criteria[key] = raw.trim();
    }
  }

  for (const optionKey of ALL_OPTION_KEYS) {
    if (params.get(optionKey) === 'true') {
      criteria[optionKey] = true;
    }
  }

  return criteria;
}

export function serializeCriteriaToUrl(criteria: CarSearchCriteria): URLSearchParams {
  const params = new URLSearchParams();

  if (criteria.page && criteria.page > 1) {
    params.set('page', String(criteria.page));
  }
  if (criteria.sortBy !== undefined && criteria.sortBy !== CAR_SORT_BY.Newest) {
    params.set('sortBy', String(criteria.sortBy));
  }

  for (const key of NUMERIC_KEYS) {
    const val = criteria[key];
    if (val !== undefined && Number.isFinite(val)) {
      params.set(key, String(val));
    }
  }

  for (const key of STRING_KEYS) {
    const val = criteria[key];
    if (val && val.trim() !== '') {
      params.set(key, val.trim());
    }
  }

  for (const optionKey of ALL_OPTION_KEYS) {
    if (criteria[optionKey]) {
      params.set(optionKey, 'true');
    }
  }

  return params;
}

export function countActiveFilters(criteria: CarSearchCriteria): number {
  let count = 0;

  for (const key of NUMERIC_KEYS) {
    if (criteria[key] !== undefined) count += 1;
  }
  for (const key of STRING_KEYS) {
    if (criteria[key]) count += 1;
  }
  for (const optionKey of ALL_OPTION_KEYS) {
    if (criteria[optionKey]) count += 1;
  }

  return count;
}

function parseSortBy(raw: string | null): CarSortByValue {
  const num = Number(raw);
  if (
    num === CAR_SORT_BY.Newest ||
    num === CAR_SORT_BY.PriceAsc ||
    num === CAR_SORT_BY.PriceDesc ||
    num === CAR_SORT_BY.YearDesc ||
    num === CAR_SORT_BY.MileageAsc
  ) {
    return num;
  }
  return CAR_SORT_BY.Newest;
}
