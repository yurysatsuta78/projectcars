import { useState } from 'react';
import { CarFront, KeyRound, User, Wallet } from 'lucide-react';
import { formatPhoneDisplay } from '@/shared/lib/formatters';
import { Badge, Card, Tabs } from '@/shared/ui';
import { useAuth } from '@/features/auth/hooks/AuthContext';
import { ChangePasswordTab } from '@/features/profile/components/ChangePasswordTab';
import { MyCarsTab } from '@/features/profile/components/MyCarsTab';
import { ProfileDetailsTab } from '@/features/profile/components/ProfileDetailsTab';
import { WalletAndAuctionsTab } from '@/features/billing/components/WalletAndAuctionsTab';

type ProfileTab = 'cars' | 'wallet' | 'details' | 'security';

export function ProfilePage() {
  const { user, isAdmin } = useAuth();
  const [activeTab, setActiveTab] = useState<ProfileTab>('cars');

  return (
    <div className="space-y-6">
      <Card className="flex items-center gap-4 border-gold-400/20 p-6">
        <div className="flex h-14 w-14 items-center justify-center rounded-2xl border border-gold-400/35 bg-gradient-to-br from-ember-500/25 to-gold-400/15 text-xl font-extrabold text-gold-300">
          {user?.name.slice(0, 1).toUpperCase()}
        </div>
        <div>
          <div className="flex flex-wrap items-center gap-2">
            <h1 className="text-xl font-extrabold text-white sm:text-2xl">
              {user?.name} {user?.surname}
            </h1>
            {isAdmin && <Badge variant="gold">Admin</Badge>}
          </div>
          <p className="mt-0.5 font-mono text-sm text-zinc-400">
            {user ? formatPhoneDisplay(user.phoneNumber) : ''}
          </p>
        </div>
      </Card>

      <Tabs
        layoutId="profile-tabs"
        value={activeTab}
        onChange={setActiveTab}
        options={[
          { value: 'cars', label: 'Мои объявления', icon: <CarFront className="h-4 w-4" /> },
          { value: 'wallet', label: 'Кошелёк и аукционы', icon: <Wallet className="h-4 w-4" /> },
          { value: 'details', label: 'Профиль', icon: <User className="h-4 w-4" /> },
          { value: 'security', label: 'Безопасность', icon: <KeyRound className="h-4 w-4" /> },
        ]}
      />

      <div>
        {activeTab === 'cars' && <MyCarsTab />}
        {activeTab === 'wallet' && <WalletAndAuctionsTab />}
        {activeTab === 'details' && <ProfileDetailsTab />}
        {activeTab === 'security' && <ChangePasswordTab />}
      </div>
    </div>
  );
}
