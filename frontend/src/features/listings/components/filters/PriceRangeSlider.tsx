import { useEffect, useState } from 'react';

const MAX_PRICE_USD = 150000;
const STEP_USD = 1000;

export interface PriceRangeSliderProps {
  minPriceUsd?: number;
  maxPriceUsd?: number;
  onCommitRange: (minUsd: number | undefined, maxUsd: number | undefined) => void;
}

export function PriceRangeSlider({
  minPriceUsd,
  maxPriceUsd,
  onCommitRange,
}: PriceRangeSliderProps) {
  const externalMin = Math.max(0, Math.min(minPriceUsd ?? 0, MAX_PRICE_USD));
  const externalMax = Math.max(
    externalMin,
    Math.min(maxPriceUsd ?? MAX_PRICE_USD, MAX_PRICE_USD),
  );

  const [draftMin, setDraftMin] = useState(externalMin);
  const [draftMax, setDraftMax] = useState(externalMax);

  useEffect(() => {
    setDraftMin(externalMin);
    setDraftMax(externalMax);
  }, [externalMin, externalMax]);

  const minPercent = (draftMin / MAX_PRICE_USD) * 100;
  const maxPercent = (draftMax / MAX_PRICE_USD) * 100;

  function commit(nextMin: number, nextMax: number) {
    onCommitRange(
      nextMin > 0 ? nextMin : undefined,
      nextMax < MAX_PRICE_USD ? nextMax : undefined,
    );
  }

  return (
    <div className="relative flex h-5 items-center pt-1">
      <div className="relative h-1 w-full rounded-full bg-obsidian-700">
        <div
          className="absolute h-1 rounded-full bg-gradient-to-r from-ember-500 to-ember-400"
          style={{
            left: `${minPercent}%`,
            right: `${100 - maxPercent}%`,
          }}
        />
      </div>

      <input
        type="range"
        aria-label="Минимальная цена"
        min={0}
        max={MAX_PRICE_USD}
        step={STEP_USD}
        value={draftMin}
        onChange={(e) => {
          const val = Math.min(Number(e.target.value), draftMax - STEP_USD);
          setDraftMin(Math.max(0, val));
        }}
        onPointerUp={() => commit(draftMin, draftMax)}
        onKeyUp={() => commit(draftMin, draftMax)}
        className="dual-range-input absolute inset-0 h-full w-full"
      />

      <input
        type="range"
        aria-label="Максимальная цена"
        min={0}
        max={MAX_PRICE_USD}
        step={STEP_USD}
        value={draftMax}
        onChange={(e) => {
          const val = Math.max(Number(e.target.value), draftMin + STEP_USD);
          setDraftMax(Math.min(MAX_PRICE_USD, val));
        }}
        onPointerUp={() => commit(draftMin, draftMax)}
        onKeyUp={() => commit(draftMin, draftMax)}
        className="dual-range-input absolute inset-0 h-full w-full"
      />
    </div>
  );
}
