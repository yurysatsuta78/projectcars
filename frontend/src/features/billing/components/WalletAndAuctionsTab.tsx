import { useState } from 'react';
import { Link } from 'react-router-dom';
import { CreditCard, Gavel, Receipt, ShieldAlert } from 'lucide-react';
import { formatDate, formatNumber } from '@/shared/lib/formatters';
import { Badge, Button, Card, EmptyState, Pagination, Skeleton, Tabs } from '@/shared/ui';
import {
  useBillingOverview,
  useBillingTransactions,
} from '@/features/billing/hooks/useBillingQueries';
import { RECEIPT_TYPE_META } from '@/features/billing/types/billingTypes';
import { useMyAuctionBids, useMyAuctionLots } from '@/features/auctions/hooks/useAuctionQueries';
import { AuctionCard } from '@/features/auctions/components/AuctionCard';

type SubTab = 'receipts' | 'my-lots' | 'my-bids';

export function WalletAndAuctionsTab() {
  const [subTab, setSubTab] = useState<SubTab>('receipts');
  const [txPage, setTxPage] = useState(1);

  const overviewQuery = useBillingOverview();
  const transactionsQuery = useBillingTransactions(txPage, 15, subTab === 'receipts');
  const myLotsQuery = useMyAuctionLots(1, subTab === 'my-lots');
  const myBidsQuery = useMyAuctionBids(1, subTab === 'my-bids');

  const overview = overviewQuery.data;

  return (
    <div className="space-y-6">
      <Card className="border-gold-400/20 p-6">
        <div className="flex flex-col gap-4 lg:flex-row lg:items-center lg:justify-between">
          <div className="space-y-2">
            <div className="flex items-center gap-2 text-sm font-semibold text-gold-300">
              <CreditCard className="h-4 w-4" />
              Задатки по банковской карте (USD)
            </div>
            {overviewQuery.isLoading ? (
              <Skeleton className="h-9 w-56" />
            ) : (
              <div className="flex flex-wrap items-baseline gap-6">
                <div>
                  <span className="block text-xs text-zinc-400">Активные холды на картах</span>
                  <span className="text-3xl font-extrabold text-white">
                    ${formatNumber(overview?.totalFrozenAmount ?? 0)}
                  </span>
                </div>
                <div>
                  <span className="block text-xs text-zinc-400">Активных задатков</span>
                  <span className="text-xl font-bold text-gold-300">
                    {overview?.activeHolds.length ?? 0}
                  </span>
                </div>
              </div>
            )}
            <p className="text-xs text-zinc-400">
              Задаток $50 временно блокируется на вашей карте через платёжный шлюз при подаче заявки или первой ставке. При отсутствии нарушений деньги автоматически возвращаются на ту же карту.
            </p>
          </div>

          <Link to="/auctions/new" className="shrink-0">
            <Button size="sm" leftIcon={<Gavel className="h-4 w-4" />}>
              Выставить авто на аукцион
            </Button>
          </Link>
        </div>

        {overview && overview.activeHolds.length > 0 && (
          <div className="mt-5 space-y-2 border-t border-white/10 pt-4">
            <span className="text-xs font-semibold uppercase tracking-wider text-zinc-400">
              Текущие холды
            </span>
            <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
              {overview.activeHolds.map((hold) => (
                <Link
                  key={hold.id}
                  to={`/auctions/${hold.lotId}`}
                  className="flex items-center justify-between rounded-xl border border-white/10 bg-obsidian-950/60 px-4 py-3 text-xs transition-colors hover:border-gold-400/40"
                >
                  <div>
                    <span className="font-semibold text-white">
                      {hold.role === 'Seller' ? 'Задаток продавца' : 'Задаток участника'}
                    </span>
                    <span className="mt-0.5 block text-zinc-400">
                      {hold.cardLast4 ? `Карта •••• ${hold.cardLast4}` : 'Банковская карта'} · {formatDate(hold.createdAtUtc)}
                    </span>
                  </div>
                  <Badge variant="orange">${formatNumber(hold.amount)}</Badge>
                </Link>
              ))}
            </div>
          </div>
        )}

        {overview?.isAuctionBanned && overview.auctionBannedUntilUtc && (
          <div className="mt-5 flex items-start gap-3 rounded-xl border border-red-500/35 bg-red-500/10 p-4 text-sm text-red-200">
            <ShieldAlert className="mt-0.5 h-5 w-5 shrink-0 text-red-400" />
            <div>
              <p className="font-bold">
                Участие в аукционах временно ограничено до {formatDate(overview.auctionBannedUntilUtc)}
              </p>
              {overview.banReason && <p className="mt-1 text-xs text-red-300/90">{overview.banReason}</p>}
            </div>
          </div>
        )}
      </Card>

      <Tabs
        layoutId="wallet-subtabs"
        value={subTab}
        onChange={setSubTab}
        options={[
          { value: 'receipts', label: 'История по картам', icon: <Receipt className="h-4 w-4" /> },
          { value: 'my-lots', label: 'Мои лоты', icon: <Gavel className="h-4 w-4" /> },
          { value: 'my-bids', label: 'Мои ставки', icon: <CreditCard className="h-4 w-4" /> },
        ]}
      />

      {subTab === 'receipts' && (
        <Card className="overflow-hidden p-0">
          {transactionsQuery.isLoading ? (
            <div className="space-y-3 p-6">
              <Skeleton className="h-10 w-full" />
              <Skeleton className="h-10 w-full" />
            </div>
          ) : !transactionsQuery.data || transactionsQuery.data.items.length === 0 ? (
            <div className="p-6">
              <EmptyState
                icon={<Receipt className="h-7 w-7" />}
                title="Операций по картам пока нет"
                description="Квитанции о заморозке и возврате задатков появятся здесь после участия в аукционах."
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
                      <th className="px-4 py-3">Карта</th>
                      <th className="px-4 py-3">Описание</th>
                      <th className="px-4 py-3 text-right">Сумма</th>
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
                          <td className="whitespace-nowrap px-4 py-3 font-mono text-xs text-zinc-300">
                            {tx.cardLast4 ? `•••• ${tx.cardLast4}` : '—'}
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
