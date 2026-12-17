import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react';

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

const THEME_STORAGE_KEY = 'projectcars_theme';
const THEME_TRANSITION_MS = 350;

function readInitialTheme(): ThemeId {
  if (typeof window === 'undefined') return 'gold';
  try {
    const saved = window.localStorage.getItem(THEME_STORAGE_KEY);
    if (saved && THEMES.some((t) => t.id === saved)) {
      return saved as ThemeId;
    }
  } catch {
    // Ignore storage errors
  }
  return 'gold';
}

interface ThemeContextValue {
  theme: ThemeId;
  themeConfig: ThemeConfig;
  setTheme: (next: ThemeId) => void;
}

const ThemeContext = createContext<ThemeContextValue | null>(null);

export function ThemeProvider({ children }: { children: ReactNode }) {
  const [theme, setThemeState] = useState<ThemeId>(readInitialTheme);
  const transitionTimerRef = useRef<number | null>(null);

  // Apply data-theme attribute on <html>
  useEffect(() => {
    document.documentElement.dataset.theme = theme;
  }, [theme]);

  // Preload all hero car images so theme switching has no image pop-in
  useEffect(() => {
    THEMES.forEach((item) => {
      const img = new Image();
      img.src = item.heroImage;
    });
  }, []);

  const setTheme = useCallback((next: ThemeId) => {
    setThemeState((current) => {
      if (current === next) return current;

      const root = document.documentElement;
      root.classList.add('theme-transition');
      if (transitionTimerRef.current !== null) {
        window.clearTimeout(transitionTimerRef.current);
      }
      transitionTimerRef.current = window.setTimeout(() => {
        root.classList.remove('theme-transition');
        transitionTimerRef.current = null;
      }, THEME_TRANSITION_MS);

      try {
        window.localStorage.setItem(THEME_STORAGE_KEY, next);
      } catch {
        // Ignore storage errors
      }
      return next;
    });
  }, []);

  useEffect(() => {
    return () => {
      if (transitionTimerRef.current !== null) {
        window.clearTimeout(transitionTimerRef.current);
      }
    };
  }, []);

  const themeConfig = useMemo(
    () => THEMES.find((t) => t.id === theme) ?? THEMES[0],
    [theme],
  );

  const value = useMemo(
    () => ({ theme, themeConfig, setTheme }),
    [theme, themeConfig, setTheme],
  );

  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>;
}

export function useTheme(): ThemeContextValue {
  const ctx = useContext(ThemeContext);
  if (!ctx) {
    throw new Error('useTheme must be used inside ThemeProvider');
  }
  return ctx;
}
