import { describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { CAR_STATUS, DEFAULT_CAR_OPTIONS } from '@/shared/config/carConstants';
import { CurrencyProvider } from '@/shared/config/currency';
import { CarCard } from '@/features/listings/components/CarCard';
import type { Car } from '@/features/listings/types/carTypes';

const SAMPLE_CAR: Car = {
  id: '22222222-2222-2222-2222-222222222222',
  price: 20000,
  engineVolume: 2.0,
  transmissionType: 'Автомат',
  bodyType: 'Седан',
  engineType: 'Бензин',
  driveTrain: 'Задний привод',
  enginePower: 245,
  mileage: 64000,
  prodYear: 2021,
  color: 'Чёрный',
  interiorColor: 'Тёмный',
  interiorMaterial: 'Кожа',
  description: 'Отличное состояние',
  carState: 'С пробегом',
  registrationCountry: 'Беларусь',
  options: { ...DEFAULT_CAR_OPTIONS, isTradable: true },
  status: CAR_STATUS.Active,
  viewsCount: 42,
  createdAtUtc: new Date().toISOString(),
  generationId: '33333333-3333-3333-3333-333333333333',
  generationName: 'G20',
  modelName: '3 Series',
  brandName: 'BMW',
  cityId: '44444444-4444-4444-4444-444444444444',
  cityName: 'Минск',
  regionName: 'Минская область',
  sellerId: '55555555-5555-5555-5555-555555555555',
  sellerName: 'Иван',
  sellerPhone: '+375291234567',
  images: [],
};

describe('CarCard', () => {
  it('renders vehicle title, price, specs, tradable badge, and triggers favourite toggle', () => {
    const onToggle = vi.fn();

    render(
      <CurrencyProvider>
        <MemoryRouter>
          <CarCard car={SAMPLE_CAR} isFavourite={false} onToggleFavourite={onToggle} />
        </MemoryRouter>
      </CurrencyProvider>,
    );

    expect(screen.getByText('BMW 3 Series')).toBeInTheDocument();
    expect(screen.getByText('2021')).toBeInTheDocument();
    expect(screen.getByText(/\$20\s000/)).toBeInTheDocument();
    expect(screen.getByText('Обмен')).toBeInTheDocument();
    expect(screen.getByText('Минск')).toBeInTheDocument();

    const favButton = screen.getByRole('button', { name: 'Добавить в избранное' });
    fireEvent.click(favButton);

    expect(onToggle).toHaveBeenCalledWith(SAMPLE_CAR.id, false);
  });
});
