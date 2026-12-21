import { useState } from 'react';
import { Link } from 'react-router-dom';
import { Check, ExternalLink, Gavel, ShieldAlert, ShieldCheck, UserX, X } from 'lucide-react';
import { ApiError } from '@/shared/api/errors';
import { formatDate, formatNumber, formatPhoneDisplay } from '@/shared/lib/formatters';
import {
  Badge,
  Button,
  Card,
  Checkbox,
  EmptyState,
  Input,
  Modal,
  Select,
  Skeleton,
  Tabs,
  Textarea,
  useToast,
} from '@/shared/ui';
import {
  useAdminAuctionLots,
  useAdminAuctionMutations,
  useAuctionLotDetail,
  useBannedAuctionUsers,
} from '@/features/auctions/hooks/useAuctionQueries';
import { AUCTION_STATUS_META } from '@/features/auctions/types/auctionTypes';

type AdminAuctionSubTab = 'pending_moderation' | 'disputed' | 'bans';

export function AdminAuctionsTab() {
  const [subTab, setSubTab] = useState<AdminAuctionSubTab>('pending_moderation');
  const [selectedLotId, setSelectedLotId] = useState<string | null>(null);
  const toast = useToast();

  const moderationQuery = useAdminAuctionLots('pending_moderation', 1);
  const disputesQuery = useAdminAuctionLots('disputed', 1);
  const bannedQuery = useBannedAuctionUsers();
  const detailQuery = useAuctionLotDetail(selectedLotId ?? undefined);
  const mutations = useAdminAuctionMutations();

  // Moderation form state
  const [startImmediately, setStartImmediately] = useState(true);
  const [scheduledStartLocal, setScheduledStartLocal] = useState('');
  const [isVinVerified, setIsVinVerified] = useState(false);
  const [moderationComment, setModerationComment] = useState('');
  const [rejectReason, setRejectReason] = useState('');

  // Dispute form state
  const [resolution, setResolution] = useState<'1' | '2' | '3'>('1');
  const [banDays, setBanDays] = useState('30');
  const [resolutionComment, setResolutionComment] = useState('');

  const selectedLot = detailQuery.data;

  async function handleApprove() {
    if (!selectedLotId) return;
    try {
      await mutations.approveLot.mutateAsync({
        lotId: selectedLotId,
        startImmediately,
        scheduledStartsAtUtc: !startImmediately && scheduledStartLocal
          ? new Date(scheduledStartLocal).toISOString()
          : null,
        isVinVerified,
        comment: moderationComment.trim() || null,
      });
      setSelectedLotId(null);
      toast.success('Лот одобрен!');
    } catch (err) {
      toast.error('Ошибка одобрения', err instanceof ApiError ? err.message : undefined);
    }
  }

  async function handleReject() {
    if (!selectedLotId || !rejectReason.trim()) {
      toast.error('Укажите причину отклонения');
      return;
    }
    try {
      await mutations.rejectLot.mutateAsync({ lotId: selectedLotId, reason: rejectReason.trim() });
      setSelectedLotId(null);
      setRejectReason('');
      toast.info('Заявка отклонена, задаток $50 возвращён продавцу');
    } catch (err) {
      toast.error('Ошибка отклонения', err instanceof ApiError ? err.message : undefined);
    }
  }

  async function handleResolveDispute() {
    if (!selectedLotId || !resolutionComment.trim()) {
      toast.error('Укажите комментарий решения');
      return;
    }
    try {
      await mutations.resolveDispute.mutateAsync({
        lotId: selectedLotId,
        resolution: Number(resolution) as 1 | 2 | 3,
        comment: resolutionComment.trim(),
        banDays: resolution === '3' ? null : Number(banDays || 30),
      });
      setSelectedLotId(null);
      setResolutionComment('');
      toast.success('Спор разрешён');
    } catch (err) {
      toast.error('Ошибка разрешения спора', err instanceof ApiError ? err.message : undefined);
    }
  }

  return (
    <div className="space-y-6">
      <Tabs
        layoutId="admin-auctions-subtabs"
        value={subTab}
        onChange={setSubTab}
        options={[
          {
            value: 'pending_moderation',
            label: `На модерации (${moderationQuery.data?.totalCount ?? 0})`,
            icon: <Gavel className="h-4 w-4" />,
          },
          {
            value: 'disputed',
            label: `Споры (${disputesQuery.data?.totalCount ?? 0})`,
            icon: <ShieldAlert className="h-4 w-4" />,
          },
          {
            value: 'bans',
            label: `Блокировки (${bannedQuery.data?.length ?? 0})`,
            icon: <UserX className="h-4 w-4" />,
          },
        ]}
      />

      {subTab === 'pending_moderation' && (
        <div className="space-y-3">
          {moderationQuery.isLoading ? (
            <Skeleton className="h-32 w-full" />
          ) : !moderationQuery.data?.items.length ? (
            <EmptyState
              icon={<ShieldCheck className="h-7 w-7" />}
              title="Нет заявок на модерации"
              description="Все поданные заявки на аукцион уже рассмотрены."
            />
          ) : (
            moderationQuery.data.items.map((lot) => (
              <Card key={lot.id} className="flex flex-wrap items-center justify-between gap-4 p-4">
                <div className="flex items-center gap-4">
                  {lot.mainImageUrl && (
                    <img src={lot.mainImageUrl} alt={lot.title} className="h-16 w-24 rounded-xl object-cover" />
                  )}
                  <div>
                    <p className="font-bold text-white">{lot.title} ({lot.prodYear})</p>
                    <p className="text-xs text-zinc-400">
                      Старт: ${formatNumber(lot.startPrice)} · Шаг: ${formatNumber(lot.bidStep)} · Продавец: {lot.sellerShortName}
                    </p>
                  </div>
                </div>
                <div className="flex items-center gap-2">
                  <Link to={`/auctions/${lot.id}`} target="_blank">
                    <Button size="sm" variant="ghost" leftIcon={<ExternalLink className="h-3.5 w-3.5" />}>
                      Открыть
                    </Button>
                  </Link>
                  <Button
                    size="sm"
                    onClick={() => {
                      setSelectedLotId(lot.id);
                      setIsVinVerified(false);
                      setStartImmediately(true);
                      setModerationComment('');
                      setRejectReason('');
                    }}
                  >
                    Проверить
                  </Button>
                </div>
              </Card>
            ))
          )}
        </div>
      )}

      {subTab === 'disputed' && (
        <div className="space-y-3">
          {disputesQuery.isLoading ? (
            <Skeleton className="h-32 w-full" />
          ) : !disputesQuery.data?.items.length ? (
            <EmptyState
              icon={<ShieldAlert className="h-7 w-7" />}
              title="Открытых споров нет"
              description="Все сделки проходят без конфликтов."
            />
          ) : (
            disputesQuery.data.items.map((lot) => (
              <Card key={lot.id} className="flex flex-wrap items-center justify-between gap-4 p-4">
                <div>
                  <div className="flex items-center gap-2">
                    <p className="font-bold text-white">{lot.title}</p>
                    <Badge variant={AUCTION_STATUS_META[lot.status].variant}>
                      {AUCTION_STATUS_META[lot.status].label}
                    </Badge>
                  </div>
                  <p className="text-xs text-zinc-400">
                    Цена: ${formatNumber(lot.currentPrice)} · Продавец: {lot.sellerShortName} · Победитель: {lot.currentWinnerShortName ?? '—'}
                  </p>
                </div>
                <Button
                  size="sm"
                  onClick={() => {
                    setSelectedLotId(lot.id);
                    setResolution('1');
                    setBanDays('30');
                    setResolutionComment('');
                  }}
                >
                  Рассмотреть спор
                </Button>
              </Card>
            ))
          )}
        </div>
      )}

      {subTab === 'bans' && (
        <div className="space-y-3">
          {bannedQuery.isLoading ? (
            <Skeleton className="h-32 w-full" />
          ) : !bannedQuery.data?.length ? (
            <EmptyState
              icon={<UserX className="h-7 w-7" />}
              title="Заблокированных пользователей нет"
              description="Активных ограничений на участие в аукционах нет."
            />
          ) : (
            bannedQuery.data.map((u) => (
              <Card key={u.userId} className="flex flex-wrap items-center justify-between gap-4 p-4">
                <div>
                  <p className="font-bold text-white">{u.fullName}</p>
                  <p className="font-mono text-xs text-zinc-400">{formatPhoneDisplay(u.phoneNumber)}</p>
                  <p className="mt-1 text-xs text-red-300">
                    Бан до {formatDate(u.bannedUntilUtc)} {u.banReason ? `— ${u.banReason}` : ''}
                  </p>
                </div>
                <div className="flex flex-wrap gap-2">
                  <Button
                    size="sm"
                    variant="secondary"
                    isLoading={mutations.updateBan.isPending}
                    onClick={() => {
                      const sevenDays = new Date(Date.now() + 7 * 86400_000).toISOString();
                      void mutations.updateBan
                        .mutateAsync({ userId: u.userId, bannedUntilUtc: sevenDays, reason: 'Срок бана сокращён администратором до 7 дней' })
                        .then(() => toast.info('Срок бана сокращён до 7 дней'));
                    }}
                  >
                    Сократить до 7 дн.
                  </Button>
                  <Button
                    size="sm"
                    variant="gold-outline"
                    isLoading={mutations.updateBan.isPending}
                    onClick={() =>
                      void mutations.updateBan
                        .mutateAsync({ userId: u.userId, bannedUntilUtc: null, reason: 'Досрочная разблокировка администратором' })
                        .then(() => toast.success('Бан снят досрочно'))
                    }
                  >
                    Снять бан
                  </Button>
                </div>
              </Card>
            ))
          )}
        </div>
      )}

      <Modal
        open={Boolean(selectedLotId)}
        onClose={() => setSelectedLotId(null)}
        title={selectedLot ? selectedLot.title : 'Загрузка...'}
      >
        {detailQuery.isLoading || !selectedLot ? (
          <Skeleton className="h-48 w-full" />
        ) : selectedLot.status === 'PendingModeration' ? (
          <div className="space-y-4">
            <div className="text-xs text-zinc-300 space-y-1">
              <p><strong>VIN:</strong> {selectedLot.vin ?? 'Не указан'}</p>
              <p><strong>Старт / Резерв:</strong> ${formatNumber(selectedLot.startPrice)} / {selectedLot.reservePrice ? `$${formatNumber(selectedLot.reservePrice)}` : 'Без резерва'}</p>
              <p><strong>Описание:</strong> {selectedLot.description}</p>
            </div>

            {selectedLot.vinPlateImageUrl && (
              <div className="space-y-1.5">
                <span className="text-xs font-bold text-emerald-300">Приватное фото таблички VIN (удалится через 24ч):</span>
                <a href={selectedLot.vinPlateImageUrl} target="_blank" rel="noreferrer">
                  <img src={selectedLot.vinPlateImageUrl} alt="VIN табличка" className="max-h-48 w-full rounded-xl object-contain bg-black" />
                </a>
              </div>
            )}

            {selectedLot.vin && (
              <Checkbox
                label="VIN подтверждён (присвоить значок «VIN подтверждён»)"
                checked={isVinVerified}
                onChange={(e) => setIsVinVerified(e.target.checked)}
              />
            )}

            <Checkbox
              label="Запустить торги сразу после одобрения"
              checked={startImmediately}
              onChange={(e) => setStartImmediately(e.target.checked)}
            />

            {!startImmediately && (
              <Input
                label="Запланированная дата старта"
                type="datetime-local"
                value={scheduledStartLocal}
                onChange={(e) => setScheduledStartLocal(e.target.value)}
              />
            )}

            <Input
              label="Комментарий модератора (опционально)"
              value={moderationComment}
              onChange={(e) => setModerationComment(e.target.value)}
            />

            <div className="flex flex-wrap justify-between gap-2 border-t border-white/10 pt-3">
              <Button size="sm" isLoading={mutations.approveLot.isPending} leftIcon={<Check className="h-4 w-4" />} onClick={() => void handleApprove()}>
                Одобрить лот
              </Button>
            </div>

            <div className="space-y-2 border-t border-white/10 pt-3">
              <Input
                label="Причина отклонения"
                placeholder="Укажите причину отказа..."
                value={rejectReason}
                onChange={(e) => setRejectReason(e.target.value)}
              />
              <Button size="sm" variant="danger" isLoading={mutations.rejectLot.isPending} leftIcon={<X className="h-4 w-4" />} onClick={() => void handleReject()}>
                Отклонить и вернуть $50
              </Button>
            </div>
          </div>
        ) : (
          <div className="space-y-4">
            {selectedLot.activeOrLatestDispute && (
              <div className="space-y-2 rounded-xl border border-white/10 bg-obsidian-950/60 p-3 text-xs text-zinc-200">
                <p><strong>Инициатор:</strong> {selectedLot.activeOrLatestDispute.openedByShortName}</p>
                <p><strong>Причина:</strong> {selectedLot.activeOrLatestDispute.reason}</p>
                {selectedLot.activeOrLatestDispute.evidenceImageUrls.length > 0 && (
                  <div className="flex flex-wrap gap-2 pt-1">
                    {selectedLot.activeOrLatestDispute.evidenceImageUrls.map((u, i) => (
                      <a key={i} href={u} target="_blank" rel="noreferrer">
                        <img src={u} alt="" className="h-16 w-20 rounded-lg object-cover" />
                      </a>
                    ))}
                  </div>
                )}
                {selectedLot.activeOrLatestDispute.counterpartyResponse && (
                  <div className="border-t border-white/10 pt-2">
                    <p><strong>Ответ второй стороны:</strong> {selectedLot.activeOrLatestDispute.counterpartyResponse}</p>
                  </div>
                )}
              </div>
            )}

            <Select
              label="Решение по спору"
              value={resolution}
              onChange={(e) => setResolution(e.target.value as '1' | '2' | '3')}
              options={[
                { value: '1', label: 'В пользу покупателя (удержать $50 продавца + бан)' },
                { value: '2', label: 'В пользу продавца (удержать $50 покупателя + бан)' },
                { value: '3', label: 'Обоюдная отмена (вернуть $50 обоим, без бана)' },
              ]}
            />

            {resolution !== '3' && (
              <Input
                label="Срок бана нарушителя (дней)"
                type="number"
                min={0}
                max={365}
                value={banDays}
                onChange={(e) => setBanDays(e.target.value)}
              />
            )}

            <Textarea
              label="Обоснование решения *"
              rows={3}
              value={resolutionComment}
              onChange={(e) => setResolutionComment(e.target.value)}
              required
            />

            <div className="flex justify-end gap-2">
              <Button variant="ghost" onClick={() => setSelectedLotId(null)}>Отмена</Button>
              <Button isLoading={mutations.resolveDispute.isPending} onClick={() => void handleResolveDispute()}>
                Вынести решение
              </Button>
            </div>
          </div>
        )}
      </Modal>
    </div>
  );
}
