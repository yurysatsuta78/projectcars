import { afterEach, describe, expect, it, vi } from 'vitest';
import { act, fireEvent, render, screen } from '@testing-library/react';
import { DebouncedNumberInput } from '@/features/listings/components/filters/DebouncedNumberInput';

describe('DebouncedNumberInput', () => {
  afterEach(() => {
    vi.useRealTimers();
  });

  it('coalesces rapid numeric typing into a single debounced commit', () => {
    vi.useFakeTimers();
    const onCommit = vi.fn();

    render(<DebouncedNumberInput placeholder="От, $" debounceMs={300} onCommit={onCommit} />);
    const input = screen.getByPlaceholderText('От, $');

    fireEvent.change(input, { target: { value: '1' } });
    fireEvent.change(input, { target: { value: '15' } });
    fireEvent.change(input, { target: { value: '15000' } });

    expect(onCommit).not.toHaveBeenCalled();

    act(() => {
      vi.advanceTimersByTime(300);
    });

    expect(onCommit).toHaveBeenCalledTimes(1);
    expect(onCommit).toHaveBeenCalledWith(15000);
  });

  it('flushes immediately on Enter key', () => {
    const onCommit = vi.fn();

    render(<DebouncedNumberInput placeholder="Год от" debounceMs={500} onCommit={onCommit} />);
    const input = screen.getByPlaceholderText('Год от');

    fireEvent.change(input, { target: { value: '2020' } });
    fireEvent.keyDown(input, { key: 'Enter' });

    expect(onCommit).toHaveBeenCalledWith(2020);
  });
});
