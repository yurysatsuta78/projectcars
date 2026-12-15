const RU_NUMBER_FORMAT = new Intl.NumberFormat('ru-RU');

export function formatNumber(value: number): string {
  return RU_NUMBER_FORMAT.format(Math.round(value));
}

export function formatMileage(mileageKm: number): string {
  return `${formatNumber(mileageKm)} км`;
}

export function formatEngineVolume(volume: number, engineType?: string): string {
  if (engineType?.toLowerCase() === 'электро' || volume === 0) {
    return 'Электро';
  }
  return `${volume.toFixed(1)} л`;
}

export function formatEnginePower(powerHp: number): string {
  return `${formatNumber(powerHp)} л.с.`;
}

export function formatDate(isoDate: string): string {
  const date = new Date(isoDate);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  return new Intl.DateTimeFormat('ru-RU', {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
  }).format(date);
}

export function formatRelativeDate(isoDate: string): string {
  const date = new Date(isoDate);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  const diffMs = Date.now() - date.getTime();
  const diffMinutes = Math.floor(diffMs / 60_000);
  if (diffMinutes < 1) return 'только что';
  if (diffMinutes < 60) return `${diffMinutes} мин. назад`;

  const diffHours = Math.floor(diffMinutes / 60);
  if (diffHours < 24) return `${diffHours} ч. назад`;

  const diffDays = Math.floor(diffHours / 24);
  if (diffDays === 1) return 'вчера';
  if (diffDays < 7) return `${diffDays} дн. назад`;

  return formatDate(isoDate);
}

export function normalizePhoneInput(raw: string): string {
  const trimmed = raw.trim();
  const hasLeadingPlus = trimmed.startsWith('+');
  const digits = trimmed.replace(/\D/g, '');
  return hasLeadingPlus ? `+${digits}` : digits;
}

export function formatPhoneDisplay(phone: string): string {
  const cleaned = normalizePhoneInput(phone);
  if (cleaned.startsWith('+375') && cleaned.length === 13) {
    return `${cleaned.slice(0, 4)} (${cleaned.slice(4, 6)}) ${cleaned.slice(6, 9)}-${cleaned.slice(9, 11)}-${cleaned.slice(11)}`;
  }
  if (cleaned.startsWith('+7') && cleaned.length === 12) {
    return `${cleaned.slice(0, 2)} (${cleaned.slice(2, 5)}) ${cleaned.slice(5, 8)}-${cleaned.slice(8, 10)}-${cleaned.slice(10)}`;
  }
  return cleaned;
}
