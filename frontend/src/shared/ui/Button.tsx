import type { ButtonHTMLAttributes, ReactNode } from 'react';
import { Loader2 } from 'lucide-react';
import { cn } from '@/shared/lib/cn';

export type ButtonVariant = 'primary' | 'gold' | 'gold-outline' | 'secondary' | 'ghost' | 'danger';
export type ButtonSize = 'sm' | 'md' | 'lg' | 'icon';

export interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: ButtonVariant;
  size?: ButtonSize;
  isLoading?: boolean;
  leftIcon?: ReactNode;
  rightIcon?: ReactNode;
}

const VARIANT_CLASSES: Record<ButtonVariant, string> = {
  primary:
    'bg-gradient-to-b from-gold-300/26 via-gold-400/18 to-gold-500/12 backdrop-blur-md text-gold-100 border border-gold-300/45 shadow-[inset_0_1px_0_var(--accent-btn-inset),0_8px_24px_-8px_var(--accent-btn-shadow)] hover:from-gold-300/36 hover:via-gold-400/26 hover:to-gold-500/18 hover:border-gold-200/65 hover:text-white hover:shadow-[inset_0_1px_0_var(--accent-btn-inset-hover),0_10px_28px_-6px_var(--accent-btn-shadow-hover)]',
  gold:
    'bg-gradient-to-b from-gold-200/34 via-gold-400/24 to-gold-500/16 backdrop-blur-md text-gold-100 border border-gold-200/55 shadow-[inset_0_1px_0_var(--accent-btn-inset-hover),0_8px_24px_-8px_var(--accent-btn-shadow-hover)] hover:from-gold-200/44 hover:via-gold-400/32 hover:to-gold-500/24 hover:border-gold-200/75 hover:text-white',
  'gold-outline':
    'bg-white/[0.04] backdrop-blur-md text-gold-200 border border-gold-400/38 shadow-[inset_0_1px_0_rgba(255,255,255,0.1)] hover:border-gold-300/65 hover:bg-gold-400/12 hover:text-gold-100',
  secondary:
    'bg-white/[0.05] backdrop-blur-md text-zinc-100 border border-white/12 shadow-[inset_0_1px_0_rgba(255,255,255,0.08)] hover:border-white/25 hover:bg-white/[0.1] hover:text-white',
  ghost:
    'bg-transparent text-zinc-300 border border-transparent hover:text-white hover:bg-white/[0.06] hover:border-white/10 backdrop-blur-sm',
  danger:
    'bg-red-500/14 backdrop-blur-md text-red-200 border border-red-400/35 shadow-[inset_0_1px_0_rgba(255,200,200,0.18)] hover:bg-red-500/22 hover:border-red-400/55 hover:text-red-100',
};

const SIZE_CLASSES: Record<ButtonSize, string> = {
  sm: 'h-9 px-3.5 text-xs rounded-lg gap-1.5',
  md: 'h-10 px-4 text-sm rounded-xl gap-2',
  lg: 'h-11 px-5 text-sm rounded-xl gap-2',
  icon: 'h-10 w-10 rounded-xl p-0',
};

export function Button({
  variant = 'primary',
  size = 'md',
  isLoading = false,
  leftIcon,
  rightIcon,
  disabled,
  className,
  children,
  type = 'button',
  ...rest
}: ButtonProps) {
  return (
    <button
      type={type}
      disabled={disabled || isLoading}
      className={cn(
        'inline-flex cursor-pointer items-center justify-center font-semibold transition-all duration-150 active:scale-[0.98] focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-gold-400/60 focus-visible:ring-offset-2 focus-visible:ring-offset-obsidian-950 disabled:pointer-events-none disabled:opacity-50',
        VARIANT_CLASSES[variant],
        SIZE_CLASSES[size],
        className,
      )}
      {...rest}
    >
      {isLoading ? <Loader2 className="h-4 w-4 animate-spin" /> : leftIcon}
      {children}
      {!isLoading && rightIcon}
    </button>
  );
}
