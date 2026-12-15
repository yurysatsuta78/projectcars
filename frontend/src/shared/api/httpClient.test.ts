import { afterEach, describe, expect, it, vi } from 'vitest';
import { z } from 'zod';
import { ApiError, parseProblemDetails } from '@/shared/api/errors';
import { apiFetch } from '@/shared/api/httpClient';

describe('httpClient and ProblemDetails', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('parses RFC 7807 ProblemDetails with validation errors', () => {
    const err = parseProblemDetails(400, {
      title: 'Validation Error',
      detail: 'Phone number is invalid',
      code: 'Validation.Phone',
      errors: [{ code: 'Phone', description: 'Phone number is invalid' }],
    });

    expect(err).toBeInstanceOf(ApiError);
    expect(err.status).toBe(400);
    expect(err.code).toBe('Validation.Phone');
    expect(err.message).toBe('Phone number is invalid');
    expect(err.errors).toHaveLength(1);
  });

  it('validates successful responses against Zod schema', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValueOnce(
      new Response(JSON.stringify({ id: '1', name: 'BMW' }), {
        status: 200,
        headers: { 'content-type': 'application/json' },
      }),
    );

    const data = await apiFetch('/api/v1/brands', {
      schema: z.object({ id: z.string(), name: z.string() }),
    });

    expect(data).toEqual({ id: '1', name: 'BMW' });
  });

  it('attempts silent refresh once on 401 and retries original request', async () => {
    const fetchMock = vi
      .spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
      .mockResolvedValueOnce(new Response(JSON.stringify({ accessToken: 'new' }), { status: 200 }))
      .mockResolvedValueOnce(
        new Response(JSON.stringify({ ok: true }), {
          status: 200,
          headers: { 'content-type': 'application/json' },
        }),
      );

    const data = await apiFetch('/api/v1/users/me', {
      schema: z.object({ ok: z.boolean() }),
    });

    expect(data).toEqual({ ok: true });
    expect(fetchMock).toHaveBeenCalledTimes(3);
    expect(fetchMock.mock.calls[1]?.[0]).toBe('/api/v1/auth/refresh');
  });
});
