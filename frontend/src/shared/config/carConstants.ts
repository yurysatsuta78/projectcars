export const TRANSMISSION_TYPES = ['Автомат', 'Механика'] as const;

export const BODY_TYPES = [
  'Седан',
  'Универсал',
  'Хэтчбек 5 дв.',
  'Хэтчбек 3 дв.',
  'Лифтбек',
  'Внедорожник 5 дв.',
  'Внедорожник 3 дв.',
  'Купе',
  'Кабриолет',
  'Родстер',
  'Минивэн',
  'Пикап',
  'Лимузин',
  'Легковой фургон',
  'Микроавтобус пассажирский',
  'Микроавтобус грузопассажирский',
  'Другой',
] as const;

export const ENGINE_TYPES = [
  'Бензин',
  'Дизель',
  'Электро',
  'Бензин(гибрид)',
  'Дизель(гибрид)',
  'Бензин(пропан-бутан)',
  'Бензин(метан)',
] as const;

export const DRIVE_TRAINS = [
  'Передний привод',
  'Задний привод',
  'Подключаемый полный привод',
  'Постоянный полный привод',
] as const;

export const CAR_STATES = [
  'С пробегом',
  'Новый',
  'Аварийный',
  'На запчасти',
] as const;

export const INTERIOR_MATERIALS = [
  'Кожа',
  'Ткань',
  'Алькантара',
  'Комбинированный',
  'Велюр',
  'Искусственная кожа',
] as const;

export const CAR_COLORS = [
  'Чёрный',
  'Белый',
  'Серый',
  'Серебристый',
  'Синий',
  'Красный',
  'Коричневый',
  'Зелёный',
  'Бежевый',
  'Оранжевый',
  'Золотой',
  'Жёлтый',
  'Фиолетовый',
  'Другой',
] as const;

export const INTERIOR_COLORS = [
  'Тёмный',
  'Светлый',
  'Чёрный',
  'Коричневый',
  'Бежевый',
  'Красный',
  'Серый',
  'Комбинированный',
] as const;

export const REGISTRATION_COUNTRIES = [
  'Беларусь',
  'Россия',
  'Казахстан',
  'ЕС',
  'США',
  'Снят с учёта',
] as const;

export const CAR_STATUS = {
  Active: 0,
  Hidden: 1,
  Sold: 2,
} as const;

export type CarStatusValue = (typeof CAR_STATUS)[keyof typeof CAR_STATUS];

export const CAR_STATUS_META: Record<
  CarStatusValue,
  { label: string; badgeVariant: 'success' | 'muted' | 'gold' }
> = {
  [CAR_STATUS.Active]: { label: 'Активно', badgeVariant: 'success' },
  [CAR_STATUS.Hidden]: { label: 'Скрыто', badgeVariant: 'muted' },
  [CAR_STATUS.Sold]: { label: 'Продано', badgeVariant: 'gold' },
};

export const CAR_SORT_BY = {
  Newest: 0,
  PriceAsc: 1,
  PriceDesc: 2,
  YearDesc: 3,
  MileageAsc: 4,
} as const;

export type CarSortByValue = (typeof CAR_SORT_BY)[keyof typeof CAR_SORT_BY];

export const CAR_SORT_OPTIONS: ReadonlyArray<{ value: CarSortByValue; label: string }> = [
  { value: CAR_SORT_BY.Newest, label: 'Сначала новые' },
  { value: CAR_SORT_BY.PriceAsc, label: 'Сначала дешевле' },
  { value: CAR_SORT_BY.PriceDesc, label: 'Сначала дороже' },
  { value: CAR_SORT_BY.YearDesc, label: 'Сначала моложе' },
  { value: CAR_SORT_BY.MileageAsc, label: 'Меньше пробег' },
];

export const ROLE_TYPE = {
  Admin: 1,
  User: 2,
} as const;

export type RoleTypeValue = (typeof ROLE_TYPE)[keyof typeof ROLE_TYPE];

export interface CarOptionsMap {
  towBar: boolean;
  roofRails: boolean;
  sunRoof: boolean;
  panoramicRoof: boolean;
  rainSensor: boolean;
  rearViewCamera: boolean;
  parkingSensors: boolean;
  blindSpotSensor: boolean;
  heatedSeats: boolean;
  heatedWindshield: boolean;
  heatedMirrors: boolean;
  heatedSteeringWheel: boolean;
  autonomousHeater: boolean;
  climateControl: boolean;
  airConditioner: boolean;
  cruiseControl: boolean;
  steeringWheelMultimedia: boolean;
  electricSeats: boolean;
  frontElectroWindows: boolean;
  rearElectroWindows: boolean;
  airBags: boolean;
  isTradable: boolean;
  isRegistered: boolean;
  abs: boolean;
  esp: boolean;
  asr: boolean;
  immobilizer: boolean;
  signaling: boolean;
}

export type CarOptionKey = keyof CarOptionsMap;

export const DEFAULT_CAR_OPTIONS: CarOptionsMap = {
  towBar: false,
  roofRails: false,
  sunRoof: false,
  panoramicRoof: false,
  rainSensor: false,
  rearViewCamera: false,
  parkingSensors: false,
  blindSpotSensor: false,
  heatedSeats: false,
  heatedWindshield: false,
  heatedMirrors: false,
  heatedSteeringWheel: false,
  autonomousHeater: false,
  climateControl: false,
  airConditioner: false,
  cruiseControl: false,
  steeringWheelMultimedia: false,
  electricSeats: false,
  frontElectroWindows: false,
  rearElectroWindows: false,
  airBags: false,
  isTradable: false,
  isRegistered: false,
  abs: false,
  esp: false,
  asr: false,
  immobilizer: false,
  signaling: false,
};

export interface CarOptionGroup {
  title: string;
  items: ReadonlyArray<{ key: CarOptionKey; label: string }>;
}

export const CAR_OPTION_GROUPS: ReadonlyArray<CarOptionGroup> = [
  {
    title: 'Безопасность и охрана',
    items: [
      { key: 'abs', label: 'ABS' },
      { key: 'esp', label: 'ESP (курсовая устойчивость)' },
      { key: 'asr', label: 'ASR (антипробуксовка)' },
      { key: 'airBags', label: 'Подушки безопасности' },
      { key: 'immobilizer', label: 'Иммобилайзер' },
      { key: 'signaling', label: 'Сигнализация' },
    ],
  },
  {
    title: 'Комфорт и салон',
    items: [
      { key: 'climateControl', label: 'Климат-контроль' },
      { key: 'airConditioner', label: 'Кондиционер' },
      { key: 'cruiseControl', label: 'Круиз-контроль' },
      { key: 'steeringWheelMultimedia', label: 'Управление мультимедиа с руля' },
      { key: 'electricSeats', label: 'Электрорегулировка сидений' },
      { key: 'frontElectroWindows', label: 'Передние электростеклоподъёмники' },
      { key: 'rearElectroWindows', label: 'Задние электростеклоподъёмники' },
    ],
  },
  {
    title: 'Обогрев',
    items: [
      { key: 'heatedSeats', label: 'Обогрев сидений' },
      { key: 'heatedWindshield', label: 'Обогрев лобового стекла' },
      { key: 'heatedMirrors', label: 'Обогрев зеркал' },
      { key: 'heatedSteeringWheel', label: 'Обогрев руля' },
      { key: 'autonomousHeater', label: 'Автономный отопитель' },
    ],
  },
  {
    title: 'Обзор и помощь водителю',
    items: [
      { key: 'rearViewCamera', label: 'Камера заднего вида' },
      { key: 'parkingSensors', label: 'Парктроники' },
      { key: 'blindSpotSensor', label: 'Контроль мёртвых зон' },
      { key: 'rainSensor', label: 'Датчик дождя' },
    ],
  },
  {
    title: 'Экстерьер и условия',
    items: [
      { key: 'panoramicRoof', label: 'Панорамная крыша' },
      { key: 'sunRoof', label: 'Люк' },
      { key: 'roofRails', label: 'Рейлинги на крыше' },
      { key: 'towBar', label: 'Фаркоп' },
      { key: 'isTradable', label: 'Возможен обмен' },
      { key: 'isRegistered', label: 'На учёте' },
    ],
  },
];

export const MIN_CAR_YEAR = 1900;
export const MAX_CAR_YEAR = new Date().getFullYear() + 1;

export const MAX_CAR_IMAGES = 10;
export const MAX_IMAGE_SIZE_BYTES = 10 * 1024 * 1024;
export const MAX_LOGO_SIZE_BYTES = 5 * 1024 * 1024;
export const ACCEPTED_IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp', 'image/avif'] as const;
