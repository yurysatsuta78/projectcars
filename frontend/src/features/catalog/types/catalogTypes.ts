import { z } from 'zod';

export const brandSchema = z.object({
  id: z.string().uuid(),
  name: z.string(),
  imageUrl: z.string().nullable().optional(),
});

export type Brand = z.infer<typeof brandSchema>;

export const modelSchema = z.object({
  id: z.string().uuid(),
  name: z.string(),
  brandId: z.string().uuid(),
});

export type CarModel = z.infer<typeof modelSchema>;

export const generationSchema = z.object({
  id: z.string().uuid(),
  name: z.string(),
  restyling: z.boolean(),
  startYear: z.number(),
  endYear: z.number(),
  modelId: z.string().uuid(),
  imageUrl: z.string().nullable().optional(),
});

export type Generation = z.infer<typeof generationSchema>;

export const regionSchema = z.object({
  id: z.string().uuid(),
  name: z.string(),
});

export type Region = z.infer<typeof regionSchema>;

export const citySchema = z.object({
  id: z.string().uuid(),
  name: z.string(),
  regionId: z.string().uuid(),
});

export type City = z.infer<typeof citySchema>;
