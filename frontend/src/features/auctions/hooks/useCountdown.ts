import { useEffect, useState } from 'react';

const ANTI_SNIPING_THRESHOLD_MS = 2 * 60 * 1000;

export interface CountdownState {
  remainingMs: number;
  isEnded: boolean;
  isAntiSnipingWindow: boolean;
  formatted: string;
}

function computeCountdown(targetIso: string): CountdownState {
  const targetMs = new Date(targetIso).getTime();
  if (Number.isNaN(targetMs)) {
    return { remainingMs: 0, isEnded: true, isAntiSnipingWindow: false, formatted: '00:00:00' };
  }

  const remainingMs = Math.max(0, targetMs - Date.now());
  const isEnded = remainingMs === 0;
  const isAntiSnipingWindow = remainingMs > 0 && remainingMs <= ANTI_SNIPING_THRESHOLD_MS;

  const totalSeconds = Math.floor(remainingMs / 1000);
  const days = Math.floor(totalSeconds / 86400);
  const hours = Math.floor((totalSeconds % 86400) / 3600);
  const minutes = Math.floor((totalSeconds % 3600) / 60);
  const seconds = totalSeconds % 60;

  const pad = (n: number) => String(n).padStart(2, '0');
  const timeStr = `${pad(hours)}:${pad(minutes)}:${pad(seconds)}`;
  const formatted = days > 0 ? `${days}д ${timeStr}` : timeStr;

  return { remainingMs, isEnded, isAntiSnipingWindow, formatted };
}

export function useCountdown(targetIso: string): CountdownState {
  const [state, setState] = useState<CountdownState>(() => computeCountdown(targetIso));

  useEffect(() => {
    setState(computeCountdown(targetIso));
    const timer = window.setInterval(() => {
      setState(computeCountdown(targetIso));
    }, 1000);

    return () => window.clearInterval(timer);
  }, [targetIso]);

  return state;
}
