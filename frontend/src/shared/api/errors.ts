export interface ValidationErrorItem {
  code: string;
  description: string;
}

export interface ProblemDetailsPayload {
  title?: string;
  detail?: string;
  status?: number;
  code?: string;
  errors?: ValidationErrorItem[];
}

export class ApiError extends Error {
  readonly status: number;
  readonly code?: string;
  readonly title?: string;
  readonly errors: ValidationErrorItem[];

  constructor(
    message: string,
    status: number,
    options?: {
      code?: string;
      title?: string;
      errors?: ValidationErrorItem[];
    },
  ) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.code = options?.code;
    this.title = options?.title;
    this.errors = options?.errors ?? [];
  }
}

const DEFAULT_STATUS_MESSAGES: Record<number, string> = {
  400: 'Проверьте корректность заполненных данных.',
  401: 'Необходима авторизация.',
  403: 'Недостаточно прав для выполнения этого действия.',
  404: 'Запрашиваемый ресурс не найден.',
  409: 'Конфликт данных — запись с такими параметрами уже существует.',
  413: 'Размер загружаемых файлов превышает допустимый лимит.',
  429: 'Слишком много запросов. Подождите немного и повторите попытку.',
  500: 'Внутренняя ошибка сервера. Попробуйте позже.',
  502: 'Сервис временно недоступен.',
  503: 'Сервис временно недоступен.',
};

export function isApiError(error: unknown): error is ApiError {
  return error instanceof ApiError;
}

export function parseProblemDetails(status: number, payload: unknown): ApiError {
  if (payload && typeof payload === 'object') {
    const record = payload as Record<string, unknown>;
    const detail = typeof record.detail === 'string' && record.detail.trim() ? record.detail : undefined;
    const title = typeof record.title === 'string' && record.title.trim() ? record.title : undefined;
    const code = typeof record.code === 'string' ? record.code : undefined;

    const rawErrors = Array.isArray(record.errors) ? record.errors : [];
    const errors: ValidationErrorItem[] = rawErrors
      .filter((item): item is Record<string, unknown> => Boolean(item && typeof item === 'object'))
      .map((item) => ({
        code: typeof item.code === 'string' ? item.code : 'Validation',
        description: typeof item.description === 'string' ? item.description : '',
      }))
      .filter((item) => item.description.length > 0);

    const message =
      detail ??
      (errors.length > 0 ? errors.map((e) => e.description).join(' ') : undefined) ??
      title ??
      DEFAULT_STATUS_MESSAGES[status] ??
      `Ошибка запроса (HTTP ${status})`;

    return new ApiError(message, status, { code, title, errors });
  }

  return new ApiError(DEFAULT_STATUS_MESSAGES[status] ?? `Ошибка запроса (HTTP ${status})`, status);
}

export function getErrorMessage(error: unknown, fallback = 'Произошла непредвиденная ошибка.'): string {
  if (isApiError(error)) {
    return error.message;
  }
  if (error instanceof Error && error.message.trim()) {
    return error.message;
  }
  return fallback;
}
