import { Component, type ErrorInfo, type ReactNode } from 'react';
import { AlertTriangle, Home, RotateCw } from 'lucide-react';
import { Button } from '@/shared/ui/Button';

interface ErrorBoundaryProps {
  children: ReactNode;
}

interface ErrorBoundaryState {
  hasError: boolean;
  errorMessage: string | null;
}

export class ErrorBoundary extends Component<ErrorBoundaryProps, ErrorBoundaryState> {
  override state: ErrorBoundaryState = {
    hasError: false,
    errorMessage: null,
  };

  static getDerivedStateFromError(error: Error): ErrorBoundaryState {
    return {
      hasError: true,
      errorMessage: error.message || 'Непредвиденная ошибка интерфейса',
    };
  }

  override componentDidCatch(error: Error, info: ErrorInfo): void {
    console.error('Unhandled render error:', error, info.componentStack);
  }

  private handleReload = () => {
    window.location.reload();
  };

  private handleGoHome = () => {
    this.setState({ hasError: false, errorMessage: null });
    window.location.assign('/');
  };

  override render(): ReactNode {
    if (!this.state.hasError) {
      return this.props.children;
    }

    return (
      <div className="flex min-h-screen items-center justify-center bg-obsidian-950 p-6 text-white">
        <div className="surface-card max-w-md rounded-2xl border-ember-500/30 p-8 text-center shadow-2xl">
          <div className="mx-auto flex h-14 w-14 items-center justify-center rounded-2xl border border-ember-500/35 bg-ember-500/15 text-ember-400">
            <AlertTriangle className="h-7 w-7" />
          </div>
          <h1 className="mt-4 text-xl font-extrabold text-white">Что-то пошло не так</h1>
          <p className="mt-2 text-sm text-zinc-400">
            Произошла непредвиденная ошибка при отображении страницы. Попробуйте обновить экран или вернуться в каталог.
          </p>
          {import.meta.env.DEV && this.state.errorMessage && (
            <pre className="mt-4 max-h-28 overflow-auto rounded-xl border border-white/10 bg-obsidian-900 p-3 text-left font-mono text-xs text-red-300">
              {this.state.errorMessage}
            </pre>
          )}
          <div className="mt-6 flex flex-wrap justify-center gap-3">
            <Button
              type="button"
              variant="secondary"
              leftIcon={<Home className="h-4 w-4" />}
              onClick={this.handleGoHome}
            >
              На главную
            </Button>
            <Button
              type="button"
              variant="primary"
              leftIcon={<RotateCw className="h-4 w-4" />}
              onClick={this.handleReload}
            >
              Обновить
            </Button>
          </div>
        </div>
      </div>
    );
  }
}
