import { afterEach, describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { ToastProvider } from '@/shared/ui';
import { AuthContext, type AuthContextValue } from '@/features/auth/hooks/authContextValue';
import { LoginPage } from '@/features/auth/components/LoginPage';

function renderLoginPage(loginMock: AuthContextValue['login']) {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  });

  const authValue: AuthContextValue = {
    user: null,
    isLoading: false,
    isAuthenticated: false,
    isAdmin: false,
    login: loginMock,
    register: vi.fn(),
    logout: vi.fn(),
    setUser: vi.fn(),
  };

  return render(
    <QueryClientProvider client={queryClient}>
      <ToastProvider>
        <AuthContext.Provider value={authValue}>
          <MemoryRouter initialEntries={['/login']}>
            <Routes>
              <Route path="/login" element={<LoginPage />} />
              <Route path="/" element={<div>Catalog Home</div>} />
            </Routes>
          </MemoryRouter>
        </AuthContext.Provider>
      </ToastProvider>
    </QueryClientProvider>,
  );
}

describe('LoginPage', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('validates invalid phone and short password before calling login', async () => {
    const loginMock = vi.fn();
    renderLoginPage(loginMock);

    fireEvent.change(screen.getByLabelText('Номер телефона'), { target: { value: '123' } });
    fireEvent.change(screen.getByLabelText('Пароль'), { target: { value: '123' } });
    fireEvent.click(screen.getByRole('button', { name: 'Войти' }));

    expect(await screen.findByText(/от 9 до 15 цифр/i)).toBeInTheDocument();
    expect(screen.getByText(/Минимум 6 символов/i)).toBeInTheDocument();
    expect(loginMock).not.toHaveBeenCalled();
  });

  it('normalizes phone, submits credentials, and redirects on success', async () => {
    const loginMock = vi.fn().mockResolvedValue({
      id: '11111111-1111-1111-1111-111111111111',
      name: 'Алексей',
      surname: 'Иванов',
      phoneNumber: '+375291234567',
      roles: ['User'],
    });
    renderLoginPage(loginMock);

    fireEvent.change(screen.getByLabelText('Номер телефона'), {
      target: { value: '+375 (29) 123-45-67' },
    });
    fireEvent.change(screen.getByLabelText('Пароль'), { target: { value: 'secret123' } });
    fireEvent.click(screen.getByRole('button', { name: 'Войти' }));

    await waitFor(() => {
      expect(loginMock).toHaveBeenCalledWith({
        phoneNumber: '+375291234567',
        password: 'secret123',
      });
    });

    expect(await screen.findByText('Catalog Home')).toBeInTheDocument();
  });

  it('displays server error when login rejects', async () => {
    const loginMock = vi.fn().mockRejectedValue(new Error('Неверный пароль'));
    renderLoginPage(loginMock);

    fireEvent.change(screen.getByLabelText('Номер телефона'), {
      target: { value: '+375291234567' },
    });
    fireEvent.change(screen.getByLabelText('Пароль'), { target: { value: 'wrongpass' } });
    fireEvent.click(screen.getByRole('button', { name: 'Войти' }));

    expect(await screen.findByText('Неверный пароль')).toBeInTheDocument();
  });
});
