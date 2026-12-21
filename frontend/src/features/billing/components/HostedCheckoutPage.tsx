import { useState } from 'react';
import { useNavigate, useParams, useSearchParams } from 'react-router-dom';
import { CheckCircle2, CreditCard, Lock, ShieldCheck, XCircle } from 'lucide-react';
import { ApiError } from '@/shared/api/errors';
import { formatNumber } from '@/shared/lib/formatters';
import { Badge, Button, Card, Input, Skeleton, useToast } from '@/shared/ui';
import {
  useCheckoutSession,
  useSubmitCheckoutWebhook,
} from '@/features/billing/hooks/useBillingQueries';

function formatCardNumberInput(raw: string): string {
  const digits = raw.replace(/\D/g, '').slice(0, 16);
  return digits.replace(/(\d{4})(?=\d)/g, '$1 ');
}

function formatExpiryInput(raw: string): string {
  const digits = raw.replace(/\D/g, '').slice(0, 4);
  if (digits.length <= 2) return digits;
  return `${digits.slice(0, 2)}/${digits.slice(2)}`;
}

export function HostedCheckoutPage() {
  const { sessionId } = useParams<{ sessionId: string }>();
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const toast = useToast();

  const sessionQuery = useCheckoutSession(sessionId);
  const webhookMutation = useSubmitCheckoutWebhook();

  const [cardNumber, setCardNumber] = useState('');
  const [expiry, setExpiry] = useState('');
  const [cvc, setCvc] = useState('');
  const [cardHolder, setCardHolder] = useState('');
  const [resultState, setResultState] = useState<{
    status: 'Authorized' | 'Declined' | 'Cancelled';
    message: string;
  } | null>(null);

  const session = sessionQuery.data;
  const returnTo = searchParams.get('returnTo') || (session ? `/auctions/${session.lotId}` : '/auctions');

  function applyPreset(number: string, holder: string) {
    setCardNumber(formatCardNumberInput(number));
    setExpiry('12/29');
    setCvc('777');
    setCardHolder(holder);
  }

  async function handleAuthorize(e: React.FormEvent) {
    e.preventDefault();
    if (!sessionId) return;

    try {
      const res = await webhookMutation.mutateAsync({
        sessionId,
        cancelled: false,
        cardNumber,
        expiry,
        cvc,
        cardHolder,
      });

      if (res.status === 'Authorized') {
        setResultState({
          status: 'Authorized',
          message: res.message ?? 'Задаток $50 успешно заморожен на карте.',
        });
        toast.success('Оплата подтверждена банком', res.message ?? undefined);
        window.setTimeout(() => navigate(returnTo, { replace: true }), 1400);
      } else {
        setResultState({
          status: 'Declined',
          message: res.message ?? 'Банк отклонил операцию.',
        });
        toast.error('Банк отклонил карту', res.message ?? undefined);
      }
    } catch (err) {
      toast.error('Проверьте данные карты', err instanceof ApiError ? err.message : undefined);
    }
  }

  async function handleCancel() {
    if (!sessionId) return;
    try {
      await webhookMutation.mutateAsync({ sessionId, cancelled: true });
      setResultState({
        status: 'Cancelled',
        message: 'Предавторизация отменена. Деньги на карте не затронуты.',
      });
      toast.info('Оплата отменена');
      window.setTimeout(() => navigate(returnTo, { replace: true }), 1000);
    } catch (err) {
      toast.error('Ошибка отмены', err instanceof ApiError ? err.message : undefined);
    }
  }

  if (sessionQuery.isLoading) {
    return (
      <div className="mx-auto max-w-lg py-10">
        <Skeleton className="h-[460px] w-full rounded-2xl" />
      </div>
    );
  }

  if (!session) {
    return (
      <div className="mx-auto max-w-lg py-10">
        <Card className="space-y-4 p-8 text-center">
          <p className="text-lg font-bold text-white">Платёжная сессия не найдена</p>
          <Button variant="secondary" onClick={() => navigate('/auctions')}>
            Вернуться к аукционам
          </Button>
        </Card>
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-lg py-6">
      <Card className="overflow-hidden border-gold-400/30 p-0 shadow-2xl">
        <div className="flex items-center justify-between border-b border-white/10 bg-obsidian-950/90 px-6 py-4">
          <div className="flex items-center gap-2.5">
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-gold-400/15 text-gold-300">
              <CreditCard className="h-5 w-5" />
            </div>
            <div>
              <p className="text-sm font-extrabold text-white">ProjectCars Pay</p>
              <p className="text-[11px] text-zinc-400">Платёжный шлюз · Предавторизация (холд)</p>
            </div>
          </div>
          <Badge variant="success">
            <Lock className="h-3 w-3" />
            3-D Secure
          </Badge>
        </div>

        <div className="space-y-5 p-6">
          <div className="flex items-baseline justify-between rounded-xl border border-white/10 bg-obsidian-950/60 p-4">
            <div>
              <span className="block text-xs text-zinc-400">
                {session.role === 'Seller'
                  ? 'Гарантийный задаток продавца'
                  : 'Гарантийный задаток участника торгов'}
              </span>
              <span className="mt-0.5 block text-[11px] text-zinc-500">
                Сумма временно блокируется на карте и возвращается автоматически
              </span>
            </div>
            <span className="text-2xl font-extrabold text-gold-300">
              ${formatNumber(session.amount)}
            </span>
          </div>

          {resultState ? (
            <div className="space-y-4 py-4 text-center">
              {resultState.status === 'Authorized' ? (
                <CheckCircle2 className="mx-auto h-12 w-12 text-emerald-400" />
              ) : (
                <XCircle className="mx-auto h-12 w-12 text-red-400" />
              )}
              <p className="text-base font-bold text-white">{resultState.message}</p>
              <Button variant="secondary" onClick={() => navigate(returnTo, { replace: true })}>
                Вернуться к лоту
              </Button>
            </div>
          ) : session.status !== 'Pending' ? (
            <div className="space-y-4 py-4 text-center">
              <p className="text-sm text-zinc-300">
                Эта платёжная сессия уже завершена (статус: <strong>{session.status}</strong>).
              </p>
              <Button variant="secondary" onClick={() => navigate(returnTo, { replace: true })}>
                Вернуться к лоту
              </Button>
            </div>
          ) : (
            <form onSubmit={(e) => void handleAuthorize(e)} className="space-y-4" noValidate>
              <div className="rounded-xl border border-white/8 bg-white/[0.02] p-3">
                <p className="mb-2 text-[11px] font-semibold uppercase tracking-wider text-zinc-400">
                  Тестовые карты (для проверки шлюза)
                </p>
                <div className="flex flex-wrap gap-2">
                  <Button
                    type="button"
                    size="sm"
                    variant="gold-outline"
                    onClick={() => applyPreset('4242424242424242', 'IVAN IVANOV')}
                  >
                    4242 •••• 4242 (Успех)
                  </Button>
                  <Button
                    type="button"
                    size="sm"
                    variant="danger"
                    onClick={() => applyPreset('4000000000000002', 'DECLINED CARD')}
                  >
                    4000 •••• 0002 (Отказ банка)
                  </Button>
                </div>
              </div>

              <Input
                label="Номер карты"
                placeholder="0000 0000 0000 0000"
                inputMode="numeric"
                value={cardNumber}
                onChange={(e) => setCardNumber(formatCardNumberInput(e.target.value))}
                required
              />

              <div className="grid grid-cols-2 gap-3">
                <Input
                  label="Срок (MM/YY)"
                  placeholder="12/29"
                  inputMode="numeric"
                  value={expiry}
                  onChange={(e) => setExpiry(formatExpiryInput(e.target.value))}
                  required
                />
                <Input
                  label="CVC / CVV"
                  placeholder="123"
                  inputMode="numeric"
                  maxLength={4}
                  type="password"
                  value={cvc}
                  onChange={(e) => setCvc(e.target.value.replace(/\D/g, '').slice(0, 4))}
                  required
                />
              </div>

              <Input
                label="Держатель карты"
                placeholder="IVAN IVANOV"
                value={cardHolder}
                onChange={(e) => setCardHolder(e.target.value.toUpperCase())}
                required
              />

              <div className="flex items-center gap-2 text-[11px] text-zinc-400">
                <ShieldCheck className="h-4 w-4 shrink-0 text-emerald-400" />
                <span>Данные карты не сохраняются в ProjectCars — приложение получает только подтверждение холда от шлюза.</span>
              </div>

              <div className="flex flex-col gap-2 pt-2">
                <Button type="submit" isLoading={webhookMutation.isPending} className="w-full">
                  Заморозить ${formatNumber(session.amount)} на карте
                </Button>
                <Button
                  type="button"
                  variant="ghost"
                  disabled={webhookMutation.isPending}
                  onClick={() => void handleCancel()}
                  className="w-full"
                >
                  Отменить и вернуться
                </Button>
              </div>
            </form>
          )}
        </div>
      </Card>
    </div>
  );
}
