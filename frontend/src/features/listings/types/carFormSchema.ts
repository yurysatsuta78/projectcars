import { z } from 'zod';
import {
  BODY_TYPES,
  DRIVE_TRAINS,
  ENGINE_TYPES,
  TRANSMISSION_TYPES,
} from '@/shared/config/carConstants';

const CURRENT_MAX_YEAR = new Date().getFullYear() + 1;

const carFormOptionsSchema = z.object({
  towBar: z.boolean(),
  roofRails: z.boolean(),
  sunRoof: z.boolean(),
  panoramicRoof: z.boolean(),
  rainSensor: z.boolean(),
  rearViewCamera: z.boolean(),
  parkingSensors: z.boolean(),
  blindSpotSensor: z.boolean(),
  heatedSeats: z.boolean(),
  heatedWindshield: z.boolean(),
  heatedMirrors: z.boolean(),
  heatedSteeringWheel: z.boolean(),
  autonomousHeater: z.boolean(),
  climateControl: z.boolean(),
  airConditioner: z.boolean(),
  cruiseControl: z.boolean(),
  steeringWheelMultimedia: z.boolean(),
  electricSeats: z.boolean(),
  frontElectroWindows: z.boolean(),
  rearElectroWindows: z.boolean(),
  airBags: z.boolean(),
  isTradable: z.boolean(),
  isRegistered: z.boolean(),
  abs: z.boolean(),
  esp: z.boolean(),
  asr: z.boolean(),
  immobilizer: z.boolean(),
  signaling: z.boolean(),
});

const baseCarFieldsSchema = z.object({
  price: z.coerce
    .number({ invalid_type_error: 'Укажите цену' })
    .positive('Цена должна быть больше 0')
    .max(50_000_000, 'Слишком высокая цена'),
  engineVolume: z.coerce
    .number({ invalid_type_error: 'Укажите объём двигателя' })
    .min(0, 'Объём не может быть отрицательным')
    .lt(30, 'Объём должен быть меньше 30 л'),
  transmissionType: z.enum(TRANSMISSION_TYPES, {
    errorMap: () => ({ message: 'Выберите коробку передач' }),
  }),
  bodyType: z.enum(BODY_TYPES, {
    errorMap: () => ({ message: 'Выберите тип кузова' }),
  }),
  engineType: z.enum(ENGINE_TYPES, {
    errorMap: () => ({ message: 'Выберите тип двигателя' }),
  }),
  driveTrain: z.enum(DRIVE_TRAINS, {
    errorMap: () => ({ message: 'Выберите привод' }),
  }),
  enginePower: z.coerce
    .number({ invalid_type_error: 'Укажите мощность' })
    .int('Только целое число')
    .min(1, 'Мощность должна быть больше 0')
    .max(5000, 'Максимум 5000 л.с.'),
  mileage: z.coerce
    .number({ invalid_type_error: 'Укажите пробег' })
    .int('Только целое число')
    .min(0, 'Пробег не может быть отрицательным')
    .max(5_000_000, 'Слишком большой пробег'),
  prodYear: z.coerce
    .number({ invalid_type_error: 'Укажите год выпуска' })
    .int('Только целое число')
    .min(1900, 'Минимум 1900 год')
    .max(CURRENT_MAX_YEAR, `Максимум ${CURRENT_MAX_YEAR} год`),
  color: z.string().trim().min(1, 'Укажите цвет кузова').max(30, 'Максимум 30 символов'),
  interiorColor: z.string().trim().min(1, 'Укажите цвет салона').max(30, 'Максимум 30 символов'),
  interiorMaterial: z
    .string()
    .trim()
    .min(1, 'Укажите материал салона')
    .max(30, 'Максимум 30 символов'),
  description: z
    .string()
    .trim()
    .min(10, 'Опишите автомобиль подробнее (минимум 10 символов)')
    .max(2000, 'Максимум 2000 символов'),
  carState: z.string().trim().min(1, 'Укажите состояние').max(30, 'Максимум 30 символов'),
  registrationCountry: z
    .string()
    .trim()
    .min(1, 'Укажите страну регистрации')
    .max(50, 'Максимум 50 символов'),
  cityId: z.string().uuid('Выберите город'),
  options: carFormOptionsSchema,
});

export const createCarFormSchema = baseCarFieldsSchema.extend({
  generationId: z.string().uuid('Выберите поколение автомобиля'),
});

export const editCarFormSchema = baseCarFieldsSchema;

export type CreateCarFormValues = z.infer<typeof createCarFormSchema>;
export type EditCarFormValues = z.infer<typeof editCarFormSchema>;
