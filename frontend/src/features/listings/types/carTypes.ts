import { z } from 'zod';
import { createPagedResultSchema } from '@/shared/api/schemas';
import {
  CAR_SORT_BY,
  CAR_STATUS,
  type CarOptionKey,
  type CarOptionsMap,
  type CarSortByValue,
  type CarStatusValue,
} from '@/shared/config/carConstants';

export const carOptionsSchema = z.object({
  towBar: z.boolean().default(false),
  roofRails: z.boolean().default(false),
  sunRoof: z.boolean().default(false),
  panoramicRoof: z.boolean().default(false),
  rainSensor: z.boolean().default(false),
  rearViewCamera: z.boolean().default(false),
  parkingSensors: z.boolean().default(false),
  blindSpotSensor: z.boolean().default(false),
  heatedSeats: z.boolean().default(false),
  heatedWindshield: z.boolean().default(false),
  heatedMirrors: z.boolean().default(false),
  heatedSteeringWheel: z.boolean().default(false),
  autonomousHeater: z.boolean().default(false),
  climateControl: z.boolean().default(false),
  airConditioner: z.boolean().default(false),
  cruiseControl: z.boolean().default(false),
  steeringWheelMultimedia: z.boolean().default(false),
  electricSeats: z.boolean().default(false),
  frontElectroWindows: z.boolean().default(false),
  rearElectroWindows: z.boolean().default(false),
  airBags: z.boolean().default(false),
  isTradable: z.boolean().default(false),
  isRegistered: z.boolean().default(false),
  abs: z.boolean().default(false),
  esp: z.boolean().default(false),
  asr: z.boolean().default(false),
  immobilizer: z.boolean().default(false),
  signaling: z.boolean().default(false),
});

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
  regionName: z.string().nullable().optional(),
  sellerId: z.string().uuid(),
  sellerName: z.string().nullable().optional(),
  sellerPhone: z.string().nullable().optional(),
  images: z.array(carImageSchema),
});

export type Car = z.infer<typeof carSchema>;

export const pagedCarsSchema = createPagedResultSchema(carSchema);
export type PagedCars = z.infer<typeof pagedCarsSchema>;

export interface CarSearchCriteria {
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
  // Option flags
  towBar?: boolean;
  roofRails?: boolean;
  sunRoof?: boolean;
  panoramicRoof?: boolean;
  rainSensor?: boolean;
  rearViewCamera?: boolean;
  parkingSensors?: boolean;
  blindSpotSensor?: boolean;
  heatedSeats?: boolean;
  heatedWindshield?: boolean;
  heatedMirrors?: boolean;
  heatedSteeringWheel?: boolean;
  autonomousHeater?: boolean;
  climateControl?: boolean;
  airConditioner?: boolean;
  cruiseControl?: boolean;
  steeringWheelMultimedia?: boolean;
  electricSeats?: boolean;
  frontElectroWindows?: boolean;
  rearElectroWindows?: boolean;
  airBags?: boolean;
  isTradable?: boolean;
  isRegistered?: boolean;
  abs?: boolean;
  esp?: boolean;
  asr?: boolean;
  immobilizer?: boolean;
  signaling?: boolean;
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
