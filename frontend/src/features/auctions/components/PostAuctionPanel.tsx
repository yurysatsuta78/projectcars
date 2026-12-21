import { useState } from 'react';
import {
  AlertTriangle,
  CheckCircle2,
  KeyRound,
  Phone,
  ShieldAlert,
  Upload,
  XCircle,
} from 'lucide-react';
import { ApiError } from '@/shared/api/errors';
import { formatDate, formatNumber, formatPhoneDisplay } from '@/shared/lib/formatters';
import { Badge, Button, Card, ConfirmDialog, Input, Modal, Textarea, useToast } from '@/shared/ui';
import { usePostAuctionActions } from '@/features/auctions/hooks/useAuctionQueries';
import type { AuctionLotDetail } from '@/features/auctions/types/auctionTypes';

export interface PostAuctionPanelProps {
  lot: AuctionLotDetail;
}

export function PostAuctionPanel({ lot }: PostAuctionPanelProps) {
  const toast = useToast();
  const actions = usePostAuctionActions(lot.id);

  const [dealCodeInput, setDealCodeInput] = useState('');
  const [cancelConfirmOpen, setCancelConfirmOpen] = useState(false);
  const [disputeModalOpen, setDisputeModalOpen] = useState(false);
  const [disputeReason, setDisputeReason] = useState('');
  const [disputeFiles, setDisputeFiles] = useState<File[]>([]);
  const [responseText, setResponseText] = useState('');
  const [responseFiles, setResponseFiles] = useState<File[]>([]);

  const isParticipant = lot.isCurrentUserSeller || lot.isCurrentUserWinner;
  if (
    !['ReserveNotMet', 'PendingConfirmation', 'Disputed', 'Completed', 'CancelledByBuyer', 'CancelledBySeller'].includes(
      lot.status,
    )
  ) {
    return null;
  }

  async function handleConfirmCode(e: React.FormEvent) {
    e.preventDefault();
    try {
      await actions.confirmByCode.mutateAsync(dealCodeInput.trim());
      setDealCodeInput('');
      toast.success('Сделка подтверждена!', 'Оба задатка ($50) возвращены на кошельки.');
    } catch (err) {
      toast.error('Не удалось подтвердить код', err instanceof ApiError ? err.message : undefined);
    }
  }

  async function handleOpenDispute(e: React.FormEvent) {
    e.preventDefault();
    const formData = new FormData();
    formData.append('reason', disputeReason.trim());
    for (const f of disputeFiles.slice(0, 5)) {
      formData.append('evidenceImages', f);
    }
    try {
      await actions.openDispute.mutateAsync(formData);
      setDisputeModalOpen(false);
      setDisputeReason('');
      setDisputeFiles([]);
      toast.info('Спор открыт', 'Администратор рассмотрит доказательства обеих сторон.');
    } catch (err) {
      toast.error('Ошибка открытия спора', err instanceof ApiError ? err.message : undefined);
    }
  }

  async function handleRespondDispute(e: React.FormEvent) {
    e.preventDefault();
    const formData = new FormData();
    formData.append('response', responseText.trim());
    for (const f of responseFiles.slice(0, 5)) {
      formData.append('evidenceImages', f);
    }
    try {
      await actions.respondDispute.mutateAsync(formData);
      setResponseText('');
      setResponseFiles([]);
      toast.success('Ответ по спору отправлен');
    } catch (err) {
      toast.error('Не удалось отправить ответ', err instanceof ApiError ? err.message : undefined);
    }
  }

  const dispute = lot.activeOrLatestDispute;

  return (
    <Card className="space-y-4 border-gold-400/25 p-5">
      <div className="flex items-center justify-between gap-2">
        <h2 className="text-base font-extrabold text-white">Завершение сделки</h2>
        {lot.confirmationDeadlineUtc && lot.status === 'PendingConfirmation' && (
          <Badge variant="gold">До {formatDate(lot.confirmationDeadlineUtc)}</Badge>
        )}
      </div>

      {lot.status === 'ReserveNotMet' && lot.isCurrentUserSeller && (
        <div className="space-y-3 rounded-xl border border-ember-500/30 bg-ember-500/10 p-4">
          <p className="text-sm text-zinc-200">
            Лучшая ставка <strong>${formatNumber(lot.currentPrice)}</strong> ниже резервной цены. Вы можете принять её в течение 24 часов или отказаться.
          </p>
          <div className="flex flex-wrap gap-2">
            <Button
              size="sm"
              isLoading={actions.acceptHighestBid.isPending}
              onClick={() =>
                void actions.acceptHighestBid
                  .mutateAsync()
                  .then(() => toast.success('Ставка принята, открыты контакты сделки'))
                  .catch((err) => toast.error('Ошибка', err instanceof ApiError ? err.message : undefined))
              }
            >
              Принять лучшую ставку
            </Button>
            <Button
              size="sm"
              variant="secondary"
              isLoading={actions.rejectHighestBid.isPending}
              onClick={() =>
                void actions.rejectHighestBid
                  .mutateAsync()
                  .then(() => toast.info('Вы отказались от продажи. Задатки возвращены.'))
                  .catch((err) => toast.error('Ошибка', err instanceof ApiError ? err.message : undefined))
              }
            >
              Отказаться
            </Button>
          </div>
        </div>
      )}

      {(lot.sellerContact || lot.winnerContact) && (
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          {lot.sellerContact && (
            <div className="rounded-xl border border-white/10 bg-obsidian-950/60 p-3.5">
              <span className="text-[11px] uppercase text-zinc-400">Контакты продавца</span>
              <p className="mt-1 font-bold text-white">{lot.sellerContact.fullName}</p>
              <a
                href={`tel:${lot.sellerContact.phoneNumber}`}
                className="mt-1 inline-flex items-center gap-1.5 font-mono text-sm text-gold-300 hover:underline"
              >
                <Phone className="h-3.5 w-3.5" />
                {formatPhoneDisplay(lot.sellerContact.phoneNumber)}
              </a>
            </div>
          )}
          {lot.winnerContact && (
            <div className="rounded-xl border border-white/10 bg-obsidian-950/60 p-3.5">
              <span className="text-[11px] uppercase text-zinc-400">Контакты победителя</span>
              <p className="mt-1 font-bold text-white">{lot.winnerContact.fullName}</p>
              <a
                href={`tel:${lot.winnerContact.phoneNumber}`}
                className="mt-1 inline-flex items-center gap-1.5 font-mono text-sm text-gold-300 hover:underline"
              >
                <Phone className="h-3.5 w-3.5" />
                {formatPhoneDisplay(lot.winnerContact.phoneNumber)}
              </a>
            </div>
          )}
        </div>
      )}

      {lot.status === 'PendingConfirmation' && isParticipant && (
        <div className="space-y-4">
          {lot.isCurrentUserWinner && lot.dealConfirmationCode && (
            <div className="rounded-xl border border-emerald-500/30 bg-emerald-500/10 p-4">
              <div className="flex items-center gap-2 text-xs font-semibold text-emerald-300">
                <KeyRound className="h-4 w-4" />
                Код подтверждения сделки (продиктуйте продавцу на встрече)
              </div>
              <p className="mt-2 font-mono text-3xl font-extrabold tracking-[0.25em] text-white">
                {lot.dealConfirmationCode}
              </p>
              <p className="mt-1 text-xs text-zinc-300">
                После ввода кода продавцом сделка мгновенно закроется и оба задатка ($50) вернутся.
              </p>
            </div>
          )}

          {lot.isCurrentUserSeller && (
            <form onSubmit={(e) => void handleConfirmCode(e)} className="flex flex-wrap items-end gap-2">
              <div className="w-48">
                <Input
                  label="6-значный код от покупателя"
                  placeholder="123456"
                  maxLength={6}
                  value={dealCodeInput}
                  onChange={(e) => setDealCodeInput(e.target.value.replace(/\D/g, ''))}
                  required
                />
              </div>
              <Button
                type="submit"
                isLoading={actions.confirmByCode.isPending}
                leftIcon={<CheckCircle2 className="h-4 w-4" />}
              >
                Подтвердить кодом
              </Button>
            </form>
          )}

          <div className="flex flex-wrap gap-2 border-t border-white/10 pt-3">
            <Button
              size="sm"
              variant="secondary"
              isLoading={actions.confirmDeal.isPending}
              onClick={() =>
                void actions.confirmDeal
                  .mutateAsync()
                  .then(() => toast.success('Ваше подтверждение учтено'))
                  .catch((err) => toast.error('Ошибка', err instanceof ApiError ? err.message : undefined))
              }
            >
              Подтвердить без кода
            </Button>
            <Button
              size="sm"
              variant="gold-outline"
              leftIcon={<AlertTriangle className="h-4 w-4" />}
              onClick={() => setDisputeModalOpen(true)}
            >
              Открыть спор
            </Button>
            <Button
              size="sm"
              variant="danger"
              leftIcon={<XCircle className="h-4 w-4" />}
              onClick={() => setCancelConfirmOpen(true)}
            >
              Отказаться от сделки
            </Button>
          </div>
          <p className="text-xs text-zinc-400">
            Если споры не открыты в течение 7 дней, сделка завершится автоматически и задатки вернутся.
          </p>
        </div>
      )}

      {dispute && (
        <div className="space-y-3 rounded-xl border border-red-500/30 bg-red-500/5 p-4 text-sm">
          <div className="flex items-center justify-between gap-2">
            <span className="inline-flex items-center gap-1.5 font-bold text-red-300">
              <ShieldAlert className="h-4 w-4" />
              Спор ({dispute.status === 'Open' ? 'На рассмотрении' : 'Разрешён'})
            </span>
            <span className="text-xs text-zinc-400">Открыл: {dispute.openedByShortName}</span>
          </div>
          <p className="text-zinc-200">{dispute.reason}</p>
          {dispute.evidenceImageUrls.length > 0 && (
            <div className="flex flex-wrap gap-2">
              {dispute.evidenceImageUrls.map((url, idx) => (
                <a key={idx} href={url} target="_blank" rel="noreferrer">
                  <img src={url} alt={`Доказательство ${idx + 1}`} className="h-16 w-20 rounded-lg object-cover border border-white/15" />
                </a>
              ))}
            </div>
          )}

          {dispute.counterpartyResponse && (
            <div className="border-t border-white/10 pt-3">
              <span className="text-xs font-semibold text-zinc-400">Ответ второй стороны:</span>
              <p className="mt-1 text-zinc-200">{dispute.counterpartyResponse}</p>
            </div>
          )}

          {dispute.status === 'Open' &&
            isParticipant &&
            !dispute.counterpartyResponse &&
            ((lot.isCurrentUserSeller && dispute.openedByUserId !== lot.sellerId) ||
              (lot.isCurrentUserWinner && dispute.openedByUserId !== lot.currentWinnerId)) && (
              <form onSubmit={(e) => void handleRespondDispute(e)} className="space-y-3 border-t border-white/10 pt-3">
                <Textarea
                  label="Ваш ответ и объяснение для модератора"
                  rows={3}
                  value={responseText}
                  onChange={(e) => setResponseText(e.target.value)}
                  required
                />
                <label className="inline-flex cursor-pointer items-center gap-2 rounded-lg border border-white/15 px-3 py-1.5 text-xs text-zinc-300 hover:border-gold-400/50">
                  <Upload className="h-3.5 w-3.5" />
                  Прикрепить до 5 фото ({responseFiles.length})
                  <input
                    type="file"
                    multiple
                    accept="image/jpeg,image/png,image/webp"
                    className="hidden"
                    onChange={(e) => setResponseFiles(Array.from(e.target.files ?? []).slice(0, 5))}
                  />
                </label>
                <div>
                  <Button type="submit" size="sm" isLoading={actions.respondDispute.isPending}>
                    Отправить ответ
                  </Button>
                </div>
              </form>
            )}

          {dispute.resolutionComment && (
            <div className="rounded-lg bg-obsidian-950/80 p-3 text-xs text-zinc-300">
              <strong>Вердикт администратора ({dispute.resolution}):</strong> {dispute.resolutionComment}
            </div>
          )}
        </div>
      )}

      {lot.status === 'Completed' && (
        <div className="flex items-center gap-2 rounded-xl border border-emerald-500/30 bg-emerald-500/10 p-4 text-sm text-emerald-200">
          <CheckCircle2 className="h-5 w-5 shrink-0 text-emerald-400" />
          Сделка успешно завершена. Гарантийные задатки возвращены участникам.
        </div>
      )}

      <ConfirmDialog
        open={cancelConfirmOpen}
        onClose={() => setCancelConfirmOpen(false)}
        onConfirm={() => {
          void actions.cancelDeal
            .mutateAsync('Явный отказ участника')
            .then(() => {
              setCancelConfirmOpen(false);
              toast.info('Сделка отменена');
            })
            .catch((err) => toast.error('Ошибка', err instanceof ApiError ? err.message : undefined));
        }}
        title="Отказаться от сделки?"
        description="При одностороннем отказе ваш гарантийный задаток $50 будет удержан, а участие в аукционах заблокировано на 30 дней."
        confirmLabel="Подтвердить отказ"
        variant="danger"
        isLoading={actions.cancelDeal.isPending}
      />

      <Modal open={disputeModalOpen} onClose={() => setDisputeModalOpen(false)} title="Открыть спор по сделке">
        <form onSubmit={(e) => void handleOpenDispute(e)} className="space-y-4">
          <Textarea
            label="Опишите нарушение *"
            rows={4}
            placeholder="Например: автомобиль не соответствует описанию / покупатель не вышел на связь..."
            value={disputeReason}
            onChange={(e) => setDisputeReason(e.target.value)}
            required
          />
          <div>
            <label className="inline-flex cursor-pointer items-center gap-2 rounded-xl border border-dashed border-white/20 px-4 py-2 text-xs text-zinc-300 hover:border-gold-400/50">
              <Upload className="h-4 w-4 text-gold-400" />
              Прикрепить фото/скриншоты (до 5 файлов) — выбрано: {disputeFiles.length}
              <input
                type="file"
                multiple
                accept="image/jpeg,image/png,image/webp"
                className="hidden"
                onChange={(e) => setDisputeFiles(Array.from(e.target.files ?? []).slice(0, 5))}
              />
            </label>
          </div>
          <div className="flex justify-end gap-2">
            <Button type="button" variant="ghost" onClick={() => setDisputeModalOpen(false)}>
              Отмена
            </Button>
            <Button type="submit" isLoading={actions.openDispute.isPending}>
              Отправить спор
            </Button>
          </div>
        </form>
      </Modal>
    </Card>
  );
}
