import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react';
import { cn } from '@/shared/lib/cn';

const MOBILE_MEDIA_QUERY = '(max-width: 639px)';

export function useIsMobile(): boolean {
  const [isMobile, setIsMobile] = useState(() =>
    typeof window !== 'undefined' ? window.matchMedia(MOBILE_MEDIA_QUERY).matches : false,
  );

  useEffect(() => {
    const mq = window.matchMedia(MOBILE_MEDIA_QUERY);
    const onChange = (event: MediaQueryListEvent) => setIsMobile(event.matches);
    setIsMobile(mq.matches);
    mq.addEventListener('change', onChange);
    return () => mq.removeEventListener('change', onChange);
  }, []);

  return isMobile;
}

export interface HorizontalScrollRowProps {
  children: ReactNode;
  className?: string;
  scrollStep?: number;
}

export function HorizontalScrollRow({
  children,
  className,
}: HorizontalScrollRowProps) {
  const containerRef = useRef<HTMLDivElement>(null);
  const [canScrollLeft, setCanScrollLeft] = useState(false);
  const [canScrollRight, setCanScrollRight] = useState(false);

  const updateScrollState = useCallback(() => {
    const el = containerRef.current;
    if (!el) return;
    const maxScroll = el.scrollWidth - el.clientWidth;
    setCanScrollLeft(el.scrollLeft > 4);
    setCanScrollRight(maxScroll - el.scrollLeft > 4);
  }, []);

  useEffect(() => {
    const el = containerRef.current;
    if (!el) return;

    updateScrollState();

    const onScroll = () => updateScrollState();
    const onWheel = (event: WheelEvent) => {
      if (Math.abs(event.deltaY) <= Math.abs(event.deltaX)) return;
      const maxScroll = el.scrollWidth - el.clientWidth;
      if (maxScroll <= 4) return;

      const atStart = el.scrollLeft <= 0 && event.deltaY < 0;
      const atEnd = el.scrollLeft >= maxScroll - 1 && event.deltaY > 0;
      if (atStart || atEnd) return;

      event.preventDefault();
      el.scrollLeft += event.deltaY;
    };

    const resizeObserver = new ResizeObserver(updateScrollState);
    resizeObserver.observe(el);

    el.addEventListener('scroll', onScroll, { passive: true });
    el.addEventListener('wheel', onWheel, { passive: false });
    window.addEventListener('resize', updateScrollState, { passive: true });

    return () => {
      resizeObserver.disconnect();
      el.removeEventListener('scroll', onScroll);
      el.removeEventListener('wheel', onWheel);
      window.removeEventListener('resize', updateScrollState);
    };
  }, [updateScrollState, children]);

  const maskImage =
    canScrollLeft && canScrollRight
      ? 'linear-gradient(to right, transparent 0, black 24px, black calc(100% - 28px), transparent 100%)'
      : canScrollRight
        ? 'linear-gradient(to right, black 0, black calc(100% - 28px), transparent 100%)'
        : canScrollLeft
          ? 'linear-gradient(to right, transparent 0, black 24px, black 100%)'
          : undefined;

  return (
    <div
      ref={containerRef}
      style={
        maskImage
          ? { maskImage, WebkitMaskImage: maskImage }
          : undefined
      }
      className={cn(
        'flex overflow-x-auto [scrollbar-width:none] [&::-webkit-scrollbar]:hidden sm:overflow-visible',
        className,
      )}
    >
      {children}
    </div>
  );
}
