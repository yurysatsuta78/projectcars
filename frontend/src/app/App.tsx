import { RouterProvider } from 'react-router-dom';
import { QueryClientProvider } from '@tanstack/react-query';
import { MotionConfig } from 'motion/react';
import { ErrorBoundary } from '@/app/ErrorBoundary';
import { queryClient } from '@/app/queryClient';
import { router } from '@/app/router';
import { CurrencyProvider } from '@/shared/config/currency';
import { ThemeProvider } from '@/shared/config/theme';
import { ToastProvider } from '@/shared/ui';
import { AuthProvider } from '@/features/auth/hooks/AuthContext';

export function App() {
  return (
    <ErrorBoundary>
      <MotionConfig reducedMotion="user">
        <QueryClientProvider client={queryClient}>
          <ThemeProvider>
            <CurrencyProvider>
              <ToastProvider>
                <AuthProvider>
                  <RouterProvider router={router} />
                </AuthProvider>
              </ToastProvider>
            </CurrencyProvider>
          </ThemeProvider>
        </QueryClientProvider>
      </MotionConfig>
    </ErrorBoundary>
  );
}
