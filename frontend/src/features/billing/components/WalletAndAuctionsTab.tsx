import { useState } from 'react';
import { Link } from 'react-router-dom';
import { AlertTriangle, Gavel, Plus, Receipt, ShieldAlert, Wallet as WalletIcon } from 'lucide-react';
import { formatDate, formatNumber } from '@/shared/lib/formatters';
import { Badge, Button, Card, EmptyState, Input, Pagination, Skeleton, Tabs, useToast } from '@/shared/ui';
import {
  useBillingTransactions,
  useDemoTopUp,
  useWallet,
} from '@/features/billing/hooks/useBillingQueries';
import { RECEIPT_TYPE_META } from '@/features/billing/types/billingTypes';
import { useMyAuctionBids, useMyAuctionLots } from '@/features/auctions/hooks/useAuctionQueries';
import { AuctionCard } from '@/features/auctions/components/AuctionCard';
import { ApiError } from '@/shared/api/errors';

type SubTab = 'receipts' | 'my-lots' | 'my-bids';

const QUICK_TOPUP_AMOUNTS = [100, 500, 1000] as const;

export function WalletAndAuctionsTab() {
  const [subTab, setSubTab] = useState<SubTab>('receipts');
  const [txPage, setTxPage] = useState(1);
  const [customAmount, setCustomAmount] = useState('');
  const toast = useToast();

  const walletQuery = useWallet();
  const topUpMutation = useDemoTopUp();
  const transactionsQuery = useBillingTransactions(txPage, 15, subTab === 'receipts');
  const myLotsQuery = useMyAuctionLots(1, subTab === 'my-lots');
  const myBidsQuery = useMyAuctionBids(1, subTab === 'my-bids');

  async function handleTopUp(amount: number) {
    if (!Number.isFinite(amount) || amount <= 0) {
      toast.error('Введите корректную сумму пополнения');
      return;
    }
    try {
      await topUpMutation.mutateAsync(amount);
      setCustomAmount('');
      toast.success(`Кошелёк пополнен на $${formatNumber(amount)}`);
    } catch (err) {
      toast.error('Ошибка пополнения', err instanceof ApiError ? err.message : undefined);
    }
  }

  const wallet = walletQuery.data;

  return (
    <div className="space-y-6">
      <Card className="border-gold-400/20 p-6">
        <div className="flex flex-col gap-6 lg:flex-row lg:items-center lg:justify-between">
          <div className="space-y-2">
            <div className="flex items-center gap-2 text-sm font-semibold text-gold-300">
              <WalletIcon className="h-4 w-4" />
              Кошелёк аукциона (USD)
            </div>
            {walletQuery.isLoading ? (
              <Skeleton className="h-10 w-56" />
            ) : (
              <div className="flex flex-wrap items-baseline gap-6">
                <div>
                  <span className="block text-xs text-zinc-400">Доступно</span>
                  <span className="text-3xl font-extrabold text-white">
                    ${formatNumber(wallet?.availableBalance ?? 0)}
                  </span>
                </div>
                <div>
                  <span className="block text-xs text-zinc-400">Заморожено в задатках</span>
                  <span className="text-xl font-bold text-ember-300">
                    ${formatNumber(wallet?.frozenBalance ?? 0)}
                  </span>
                </div>
              </div>
            )}
            <p className="text-xs text-zinc-400">
              Гарантийный задаток за участие или выставление лота — фиксированно $50. Возвращается автоматически при отсутствии нарушений.
            </p>
          </div>

          <div className="space-y-3">
            <div className="flex flex-wrap gap-2">
              {QUICK_TOPUP_AMOUNTS.map((amount) => (
                <Button
                  key={amount}
                  size="sm"
                  variant="gold-outline"
                  disabled={topUpMutation.isPending}
                  onClick={() => void handleTopUp(amount)}
                  leftIcon={<Plus className="h-3.5 w-3.5" />}
                >
                  ${formatNumber(amount)}
                </Button>
              ))}
            </div>
            <form
              className="flex gap-2"
              onSubmit={(e) => {
                e.preventDefault();
                void handleTopUp(Number(customAmount));
              }}
            >
              <Input
                type="number"
                min={1}
                max={100000}
                placeholder="Другая сумма ($)"
                value={customAmount}
                onChange={(e) => setCustomAmount(e.target.value)}
                className="w-44"
              />
              <Button type="submit" size="sm" isLoading={topUpMutation.isPending}>
                Демо-пополнение
              </Button>
            </form>
          </div>
        </div>

        {wallet?.isAuctionBanned && wallet.auctionBannedUntilUtc && (
          <div className="mt-5 flex items-start gap-3 rounded-xl border border-red-500/35 bg-red-500/10 p-4 text-sm text-red-200">
            <ShieldAlert className="mt-0.5 h-5 w-5 shrink-0 text-red-400" />
            <div>
              <p className="font-bold">
                Участие в аукционах временно ограничено до {formatDate(wallet.auctionBannedUntilUtc)}
              </p>
              {wallet.banReason && <p className="mt-1 text-xs text-red-300/90">{wallet.banReason}</p>}
            </div>
          </div>
        )}
      </Card>

      <div className="flex flex-wrap items-center justify-between gap-3">
        <Tabs
          layoutId="wallet-subtabs"
          value={subTab}
          onChange={setSubTab}
          options={[
            { value: 'receipts', label: 'История чеков', icon: <Receipt className="h-4 w-4" /> },
            { value: 'my-lots', label: 'Мои лоты', icon: <Gavel className="h-4 w-4" /> },
            { value: 'my-bids', label: 'Мои ставки', icon: <AlertTriangle className="h-4 w-4" /> },
          ]}
        />
        <Link to="/auctions/new">
          <Button size="sm" leftIcon={<Gavel className="h-4 w-4" />}>
            Выставить авто на аукцион
          </Button>
        </Link>
      </div>

      {subTab === 'receipts' && (
        <Card className="overflow-hidden p-0">
          {transactionsQuery.isLoading ? (
            <div className="space-y-3 p-6">
              <Skeleton className="h-10 w-full" />
              <Skeleton className="h-10 w-full" />
              <Skeleton className="h-10 w-full" />
            </div>
          ) : !transactionsQuery.data || transactionsQuery.data.items.length === 0 ? (
            <div className="p-6">
              <EmptyState
                icon={<Receipt className="h-7 w-7" />}
                title="Операций пока нет"
                description="Пополните демо-кошелёк или примите участие в аукционе, чтобы увидеть квитанции."
              />
            </div>
          ) : (
            <>
              <div className="overflow-x-auto">
                <table className="w-full text-left text-sm">
                  <thead className="border-b border-white/10 bg-obsidian-950/60 text-xs uppercase text-zinc-400">
                    <tr>
                      <th className="px-4 py-3">Дата</th>
                      <th className="px-4 py-3">Операция</th>
                      <th className="px-4 py-3">Описание</th>
                      <th className="px-4 py-3 text-right">Сумма</th>
                      <th className="px-4 py-3 text-right">Баланс после</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-white/6">
                    {transactionsQuery.data.items.map((tx) => {
                      const meta = RECEIPT_TYPE_META[tx.type];
                      return (
                        <tr key={tx.id} className="hover:bg-white/[0.02]">
                          <td className="whitespace-nowrap px-4 py-3 text-xs text-zinc-400">
                            {new Date(tx.timestampUtc).toLocaleString('ru-RU')}
                          </td>
                          <td className="px-4 py-3">
                            <Badge variant={meta.badgeVariant}>{meta.label}</Badge>
                          </td>
                          <td className="px-4 py-3 text-zinc-200">
                            {tx.description}
                            {tx.lotId && (
                              <Link
                                to={`/auctions/${tx.lotId}`}
                                className="ml-2 text-xs text-gold-400 hover:underline"
                              >
                                Открыть лот
                              </Link>
                            )}
                          </td>
                          <td className="whitespace-nowrap px-4 py-3 text-right font-bold text-white">
                            {meta.sign}${formatNumber(tx.amount)}
                          </td>
                          <td className="whitespace-nowrap px-4 py-3 text-right text-xs text-zinc-400">
                            ${formatNumber(tx.balanceAfterAvailable)} (холд ${formatNumber(tx.balanceAfterFrozen)})
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
              {transactionsQuery.data.totalPages > 1 && (
                <div className="border-t border-white/10 p-4">
                  <Pagination
                    page={txPage}
                    totalPages={transactionsQuery.data.totalPages}
                    onPageChange={setTxPage}
                  />
                </div>
              )}
            </>
          )}
        </Card>
      )}

      {subTab === 'my-lots' && (
        <div>
          {myLotsQuery.isLoading ? (
            <Skeleton className="h-48 w-full" />
          ) : !myLotsQuery.data?.items.length ? (
            <EmptyState
              icon={<Gavel className="h-7 w-7" />}
              title="Вы ещё не выставляли лоты"
              description="Подайте заявку на аукцион — после проверки модератором начнутся торги."
            />
          ) : (
            <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3">
              {myLotsQuery.data.items.map((lot) => (
                <AuctionCard key={lot.id} lot={lot} />
              ))}
            </div>
          )}
        </div>
      )}

      {subTab === 'my-bids' && (
        <div>
          {myBidsQuery.isLoading ? (
            <Skeleton className="h-48 w-full" />
          ) : !myBidsQuery.data?.items.length ? (
            <EmptyState
              icon={<Gavel className="h-7 w-7" />}
              title="Вы ещё не делали ставок"
              description="Перейдите в раздел «Аукцион», чтобы выбрать интересный автомобиль."
            />
          ) : (
            <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3">
              {myBidsQuery.data.items.map((lot) => (
                <AuctionCard key={lot.id} lot={lot} />
              ))}
            </div>
          )}
        </div>
      )}
    </div>
  );
}
