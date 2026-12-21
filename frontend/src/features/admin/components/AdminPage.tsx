import { useState } from 'react';
import { CarFront, Gavel, Layers, MapPin, Shield, Users } from 'lucide-react';
import { Tabs } from '@/shared/ui';
import { AdminCarsTab } from '@/features/admin/components/AdminCarsTab';
import { AdminLocationsTab } from '@/features/admin/components/AdminLocationsTab';
import { AdminUsersTab } from '@/features/admin/components/AdminUsersTab';
import { AdminVehiclesTab } from '@/features/admin/components/AdminVehiclesTab';
import { AdminAuctionsTab } from '@/features/auctions/components/AdminAuctionsTab';

type AdminTab = 'cars' | 'auctions' | 'vehicles' | 'locations' | 'users';

export function AdminPage() {
  const [tab, setTab] = useState<AdminTab>('cars');

  return (
    <div className="space-y-6">
      <div className="flex items-center gap-3">
        <div className="flex h-11 w-11 items-center justify-center rounded-2xl border border-gold-400/35 bg-gold-400/10 text-gold-300">
          <Shield className="h-5 w-5" />
        </div>
        <div>
          <h1 className="text-2xl font-extrabold text-white sm:text-3xl">Админ-панель</h1>
          <p className="text-sm text-zinc-400">
            Модерация объявлений, управление справочниками и ролями пользователей
          </p>
        </div>
      </div>

      <Tabs
        layoutId="admin-tabs"
        value={tab}
        onChange={setTab}
        options={[
          { value: 'cars', label: 'Объявления', icon: <CarFront className="h-4 w-4" /> },
          { value: 'auctions', label: 'Аукционы', icon: <Gavel className="h-4 w-4" /> },
          { value: 'vehicles', label: 'Авто-каталог', icon: <Layers className="h-4 w-4" /> },
          { value: 'locations', label: 'Локации', icon: <MapPin className="h-4 w-4" /> },
          { value: 'users', label: 'Пользователи', icon: <Users className="h-4 w-4" /> },
        ]}
      />

      <div>
        {tab === 'cars' && <AdminCarsTab />}
        {tab === 'auctions' && <AdminAuctionsTab />}
        {tab === 'vehicles' && <AdminVehiclesTab />}
        {tab === 'locations' && <AdminLocationsTab />}
        {tab === 'users' && <AdminUsersTab />}
      </div>
    </div>
  );
}
