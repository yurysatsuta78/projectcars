import type { ZodType, ZodTypeDef } from 'zod';
import { ApiError, parseProblemDetails } from '@/shared/api/errors';

export interface ApiRequestOptions<T> {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';
  body?: unknown;
  headers?: Record<string, string>;
  signal?: AbortSignal;
  schema?: ZodType<T, ZodTypeDef, unknown>;
  skipAuthRefresh?: boolean;
}

const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL as string | undefined)?.replace(/\/$/, '') ?? '';
const LOCAL_MINIO_URL_RE = /^https?:\/\/(?:localhost|127\.0\.0\.1):9000(\/.*)$/;

function rewriteLocalMinioUrl(_key: string, value: unknown): unknown {
  if (typeof value === 'string') {
    const match = LOCAL_MINIO_URL_RE.exec(value);
    if (match) {
      return `/minio${match[1]}`;
    }
  }
  return value;
}

let activeRefreshPromise: Promise<boolean> | null = null;
let onAuthFailureHandler: (() => void) | null = null;

export function setOnAuthFailure(handler: (() => void) | null): void {
  onAuthFailureHandler = handler;
}

function buildUrl(path: string): string {
  const normalizedPath = path.startsWith('/') ? path : `/${path}`;
  return `${API_BASE_URL}${normalizedPath}`;
}

async function tryRefreshSession(): Promise<boolean> {
  if (activeRefreshPromise) {
    return activeRefreshPromise;
  }

  activeRefreshPromise = (async () => {
    try {
      const response = await fetch(buildUrl('/api/v1/auth/refresh'), {
        method: 'POST',
        credentials: 'include',
      });
      if (!response.ok) {
        onAuthFailureHandler?.();
        return false;
      }
      return true;
    } catch {
      return false;
    } finally {
      activeRefreshPromise = null;
    }
  })();

  return activeRefreshPromise;
}

async function parseResponseBody(response: Response): Promise<unknown> {
  if (response.status === 204 || response.status === 205) {
    return undefined;
  }

  const contentType = response.headers.get('content-type') ?? '';
  const rawText = await response.text();
  if (!rawText) {
    return undefined;
  }

  if (contentType.includes('json') || contentType.includes('problem+json')) {
    try {
      return JSON.parse(rawText, rewriteLocalMinioUrl) as unknown;
    } catch {
      return rawText;
    }
  }

  return rawText;
}

export async function apiFetch<T = void>(
  path: string,
  options: ApiRequestOptions<T> = {},
): Promise<T> {
  const { method = 'GET', body, headers = {}, signal, schema, skipAuthRefresh = false } = options;

  const isFormData = body instanceof FormData;
  const requestHeaders: Record<string, string> = {
    Accept: 'application/json',
    ...headers,
  };

  if (body !== undefined && !isFormData && !requestHeaders['Content-Type']) {
    requestHeaders['Content-Type'] = 'application/json';
  }

  const execute = () =>
    fetch(buildUrl(path), {
      method,
      credentials: 'include',
      headers: requestHeaders,
      signal,
      body:
        body === undefined
          ? undefined
          : isFormData
            ? body
            : JSON.stringify(body),
    });

  let response: Response;
  try {
    response = await execute();
  } catch (err) {
    if (err instanceof DOMException && err.name === 'AbortError') {
      throw err;
    }
    throw new ApiError('Не удалось связаться с сервером. Проверьте подключение.', 0);
  }

  const isAuthEndpoint = path.startsWith('/api/v1/auth/');
  if (response.status === 401 && !skipAuthRefresh && !isAuthEndpoint) {
    const refreshed = await tryRefreshSession();
    if (refreshed) {
      response = await execute();
    }
  }

  const parsedPayload = await parseResponseBody(response);

  if (!response.ok) {
    throw parseProblemDetails(response.status, parsedPayload);
  }

  if (schema) {
    const result = schema.safeParse(parsedPayload);
    if (!result.success) {
      throw new ApiError('Сервер вернул неожиданный формат данных.', response.status);
    }
    return result.data;
  }

  return parsedPayload as T;
}
