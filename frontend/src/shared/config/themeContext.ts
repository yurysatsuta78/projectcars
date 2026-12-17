import { createContext, useContext } from 'react';

export type ThemeId = 'gold' | 'blue' | 'emerald' | 'crimson';

export interface ThemeConfig {
  id: ThemeId;
  label: string;
  swatch: string;
  heroImage: string;
}

export const THEMES: ReadonlyArray<ThemeConfig> = [
  {
    id: 'gold',
    label: 'Золото',
    swatch: '#f5b942',
    heroImage: '/hero-car.jpg',
  },
  {
    id: 'blue',
    label: 'Сапфир',
    swatch: '#3b82f6',
    heroImage: '/hero-car-blue.jpg',
  },
  {
    id: 'emerald',
    label: 'Изумруд',
    swatch: '#10b981',
    heroImage: '/hero-car-emerald.jpg',
  },
  {
    id: 'crimson',
    label: 'Рубин',
    swatch: '#ef4444',
    heroImage: '/hero-car-crimson.jpg',
  },
];

export interface ThemeContextValue {
  theme: ThemeId;
  themeConfig: ThemeConfig;
  setTheme: (next: ThemeId) => void;
}

export const ThemeContext = createContext<ThemeContextValue | null>(null);

export function useTheme(): ThemeContextValue {
  const ctx = useContext(ThemeContext);
  if (!ctx) {
    throw new Error('useTheme must be used inside ThemeProvider');
  }
  return ctx;
}
