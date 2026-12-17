import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react';
import { THEMES, ThemeContext, type ThemeId } from '@/shared/config/themeContext';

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

export function ThemeProvider({ children }: { children: ReactNode }) {
  const [theme, setThemeState] = useState<ThemeId>(readInitialTheme);
  const transitionTimerRef = useRef<number | null>(null);

  useEffect(() => {
    document.documentElement.dataset.theme = theme;
  }, [theme]);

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
