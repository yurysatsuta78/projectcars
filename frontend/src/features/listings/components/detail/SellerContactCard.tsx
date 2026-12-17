import { useState } from 'react';
import { Copy, MapPin, Phone, User as UserIcon } from 'lucide-react';
import { formatPhoneDisplay } from '@/shared/lib/formatters';
import { Button, Card, useToast } from '@/shared/ui';

export interface SellerContactCardProps {
  sellerName?: string | null;
  sellerPhone?: string | null;
  cityName?: string | null;
  regionName?: string | null;
}

export function SellerContactCard({
  sellerName,
  sellerPhone,
  cityName,
  regionName,
}: SellerContactCardProps) {
  const [phoneVisible, setPhoneVisible] = useState(false);
  const toast = useToast();

  async function handleCopyPhone() {
    if (!sellerPhone) return;
    try {
      await navigator.clipboard.writeText(sellerPhone);
      toast.success('Номер телефона скопирован');
    } catch {
      toast.error('Не удалось скопировать номер');
    }
  }

  return (
    <Card className="p-6">
      <div className="flex items-center gap-3">
        <div className="flex h-11 w-11 items-center justify-center rounded-full border border-gold-400/30 bg-ember-500/15 text-gold-300">
          <UserIcon className="h-5 w-5" />
        </div>
        <div className="min-w-0">
          <p className="truncate font-bold text-white">{sellerName || 'Частный продавец'}</p>
          <p className="flex items-center gap-1 text-xs text-zinc-400">
            <MapPin className="h-3.5 w-3.5 shrink-0 text-ember-400" />
            <span className="truncate">
              {[cityName, regionName].filter(Boolean).join(', ') || 'Локация не указана'}
            </span>
          </p>
        </div>
      </div>

      <div className="mt-4">
        {sellerPhone ? (
          phoneVisible ? (
            <div className="space-y-2">
              <a
                href={`tel:${sellerPhone}`}
                className="flex h-11 w-full items-center justify-center gap-2 rounded-xl border border-gold-400/40 bg-gold-400/10 font-mono text-base font-bold text-gold-300 transition-colors hover:bg-gold-400/20"
              >
                <Phone className="h-4 w-4" />
                {formatPhoneDisplay(sellerPhone)}
              </a>
              <Button
                type="button"
                variant="ghost"
                size="sm"
                className="w-full text-xs"
                leftIcon={<Copy className="h-3.5 w-3.5" />}
                onClick={handleCopyPhone}
              >
                Скопировать номер
              </Button>
            </div>
          ) : (
            <Button
              type="button"
              variant="gold"
              size="lg"
              className="w-full"
              leftIcon={<Phone className="h-4 w-4" />}
              onClick={() => setPhoneVisible(true)}
            >
              Показать телефон
            </Button>
          )
        ) : (
          <p className="text-center text-xs text-zinc-500">Телефон продавца не указан</p>
        )}
      </div>
    </Card>
  );
}
