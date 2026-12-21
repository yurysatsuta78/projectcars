import { useState } from 'react';
import { MessageSquare, Send } from 'lucide-react';
import { ApiError } from '@/shared/api/errors';
import { formatRelativeDate } from '@/shared/lib/formatters';
import { Button, Card, Textarea, useToast } from '@/shared/ui';
import { useAuth } from '@/features/auth/hooks/AuthContext';
import { useAnswerQuestion, useAskQuestion } from '@/features/auctions/hooks/useAuctionQueries';
import type { AuctionLotDetail } from '@/features/auctions/types/auctionTypes';

export interface AuctionQuestionsPanelProps {
  lot: AuctionLotDetail;
}

export function AuctionQuestionsPanel({ lot }: AuctionQuestionsPanelProps) {
  const { isAuthenticated } = useAuth();
  const toast = useToast();
  const askMutation = useAskQuestion(lot.id);
  const answerMutation = useAnswerQuestion(lot.id);

  const [questionText, setQuestionText] = useState('');
  const [replyTargetId, setReplyTargetId] = useState<string | null>(null);
  const [answerText, setAnswerText] = useState('');

  const canAsk =
    isAuthenticated &&
    !lot.isCurrentUserSeller &&
    (lot.status === 'Active' || lot.status === 'Scheduled');

  async function handleAsk(e: React.FormEvent) {
    e.preventDefault();
    if (!questionText.trim()) return;
    try {
      await askMutation.mutateAsync(questionText.trim());
      setQuestionText('');
      toast.success('Вопрос опубликован');
    } catch (err) {
      toast.error('Ошибка', err instanceof ApiError ? err.message : undefined);
    }
  }

  async function handleAnswer(e: React.FormEvent, questionId: string) {
    e.preventDefault();
    if (!answerText.trim()) return;
    try {
      await answerMutation.mutateAsync({ questionId, answerText: answerText.trim() });
      setReplyTargetId(null);
      setAnswerText('');
      toast.success('Ответ опубликован');
    } catch (err) {
      toast.error('Ошибка', err instanceof ApiError ? err.message : undefined);
    }
  }

  return (
    <Card className="space-y-4 p-6">
      <div className="flex items-center gap-2">
        <MessageSquare className="h-5 w-5 text-gold-400" />
        <h2 className="text-lg font-bold text-white">
          Вопросы и ответы ({lot.questions.length})
        </h2>
      </div>

      {canAsk && (
        <form onSubmit={(e) => void handleAsk(e)} className="space-y-2">
          <Textarea
            rows={2}
            placeholder="Задайте вопрос продавцу об истории или состоянии автомобиля..."
            value={questionText}
            onChange={(e) => setQuestionText(e.target.value)}
            required
          />
          <div className="flex justify-end">
            <Button
              type="submit"
              size="sm"
              isLoading={askMutation.isPending}
              leftIcon={<Send className="h-3.5 w-3.5" />}
            >
              Задать вопрос
            </Button>
          </div>
        </form>
      )}

      {lot.questions.length === 0 ? (
        <p className="text-sm text-zinc-400">Вопросов пока нет.</p>
      ) : (
        <div className="space-y-3">
          {lot.questions.map((q) => (
            <div key={q.id} className="rounded-xl border border-white/8 bg-obsidian-950/60 p-4">
              <div className="flex items-center justify-between text-xs text-zinc-400">
                <span className="font-semibold text-zinc-200">{q.authorShortName}</span>
                <span>{formatRelativeDate(q.createdAtUtc)}</span>
              </div>
              <p className="mt-1.5 text-sm text-white">{q.questionText}</p>

              {q.answerText ? (
                <div className="mt-3 rounded-lg border border-gold-400/20 bg-gold-400/5 p-3 text-sm">
                  <span className="text-xs font-bold text-gold-300">Ответ продавца:</span>
                  <p className="mt-1 text-zinc-200">{q.answerText}</p>
                </div>
              ) : lot.isCurrentUserSeller ? (
                replyTargetId === q.id ? (
                  <form onSubmit={(e) => void handleAnswer(e, q.id)} className="mt-3 space-y-2">
                    <Textarea
                      rows={2}
                      placeholder="Напишите ответ..."
                      value={answerText}
                      onChange={(e) => setAnswerText(e.target.value)}
                      required
                    />
                    <div className="flex gap-2">
                      <Button type="submit" size="sm" isLoading={answerMutation.isPending}>
                        Ответить
                      </Button>
                      <Button type="button" size="sm" variant="ghost" onClick={() => setReplyTargetId(null)}>
                        Отмена
                      </Button>
                    </div>
                  </form>
                ) : (
                  <button
                    type="button"
                    onClick={() => {
                      setReplyTargetId(q.id);
                      setAnswerText('');
                    }}
                    className="mt-2 cursor-pointer text-xs font-semibold text-gold-400 hover:underline"
                  >
                    Ответить на вопрос
                  </button>
                )
              ) : null}
            </div>
          ))}
        </div>
      )}
    </Card>
  );
}
