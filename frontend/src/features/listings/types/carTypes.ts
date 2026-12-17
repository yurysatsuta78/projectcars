import { z } from 'zod';
import { createPagedResultSchema } from '@/shared/api/schemas';
import {
  CAR_SORT_BY,
  CAR_STATUS,
  DEFAULT_CAR_OPTIONS,
  type CarOptionKey,
  type CarOptionsMap,
  type CarSortByValue,
  type CarStatusValue,
} from '@/shared/config/carConstants';

const strictOptionShape = Object.fromEntries(
  (Object.keys(DEFAULT_CAR_OPTIONS) as CarOptionKey[]).map((key) => [key, z.boolean()]),
) as Record<CarOptionKey, z.ZodBoolean>;

const defaultOptionShape = Object.fromEntries(
  (Object.keys(DEFAULT_CAR_OPTIONS) as CarOptionKey[]).map((key) => [
    key,
    z.boolean().default(false),
  ]),
) as Record<CarOptionKey, z.ZodDefault<z.ZodBoolean>>;

export const carOptionsStrictSchema = z.object(strictOptionShape);
export const carOptionsSchema = z.object(defaultOptionShape);

export const carImageSchema = z.object({
  id: z.string().uuid(),
  imageUrl: z.string(),
  sortOrder: z.number(),
  isMain: z.boolean(),
});

export type CarImage = z.infer<typeof carImageSchema>;

const carStatusSchema = z.union([
  z.literal(CAR_STATUS.Active),
  z.literal(CAR_STATUS.Hidden),
  z.literal(CAR_STATUS.Sold),
]);

export const carSchema = z.object({
  id: z.string().uuid(),
  price: z.number(),
  engineVolume: z.number(),
  transmissionType: z.string(),
  bodyType: z.string(),
  engineType: z.string(),
  driveTrain: z.string(),
  enginePower: z.number(),
  mileage: z.number(),
  prodYear: z.number(),
  color: z.string(),
  interiorColor: z.string(),
  interiorMaterial: z.string(),
  description: z.string(),
  carState: z.string(),
  registrationCountry: z.string(),
  options: carOptionsSchema,
  status: carStatusSchema,
  viewsCount: z.number(),
  createdAtUtc: z.string(),
  updatedAtUtc: z.string().nullable().optional(),
  generationId: z.string().uuid(),
  generationName: z.string().nullable().optional(),
  modelName: z.string().nullable().optional(),
  brandName: z.string().nullable().optional(),
  cityId: z.string().uuid(),
  cityName: z.string().nullable().optional(),
  regionId: z.string().uuid().nullable().optional(),
  regionName: z.string().nullable().optional(),
  sellerId: z.string().uuid(),
  sellerName: z.string().nullable().optional(),
  sellerPhone: z.string().nullable().optional(),
  images: z.array(carImageSchema),
});

export type Car = z.infer<typeof carSchema>;

export const pagedCarsSchema = createPagedResultSchema(carSchema);
export type PagedCars = z.infer<typeof pagedCarsSchema>;

export interface CarSearchCriteria extends Partial<CarOptionsMap> {
  minPrice?: number;
  maxPrice?: number;
  minEngineVolume?: number;
  maxEngineVolume?: number;
  minEnginePower?: number;
  maxEnginePower?: number;
  minMileage?: number;
  maxMileage?: number;
  minYear?: number;
  maxYear?: number;
  transmissionType?: string;
  bodyType?: string;
  engineType?: string;
  driveTrain?: string;
  color?: string;
  interiorColor?: string;
  interiorMaterial?: string;
  carState?: string;
  registrationCountry?: string;
  searchText?: string;
  brandId?: string;
  modelId?: string;
  generationId?: string;
  regionId?: string;
  cityId?: string;
  sortBy?: CarSortByValue;
  page?: number;
  pageSize?: number;
}

export interface CreateCarPayload {
  price: number;
  engineVolume: number;
  transmissionType: string;
  bodyType: string;
  engineType: string;
  driveTrain: string;
  enginePower: number;
  mileage: number;
  prodYear: number;
  color: string;
  interiorColor: string;
  interiorMaterial: string;
  description: string;
  carState: string;
  registrationCountry: string;
  options: CarOptionsMap;
  generationId: string;
  cityId: string;
}

export type UpdateCarPayload = Omit<CreateCarPayload, 'generationId'>;

export function getCarTitle(car: Car): string {
  const parts = [car.brandName, car.modelName].filter(Boolean);
  return parts.length > 0 ? parts.join(' ') : 'Автомобиль';
}

export function getCarMainImage(car: Car): string | null {
  const main = car.images.find((img) => img.isMain);
  return main?.imageUrl ?? car.images[0]?.imageUrl ?? null;
}

export type { CarOptionKey, CarSortByValue, CarStatusValue };
export { CAR_SORT_BY, CAR_STATUS };
