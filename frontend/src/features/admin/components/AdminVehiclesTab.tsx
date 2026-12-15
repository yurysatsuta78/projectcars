import { useState } from 'react';
import { BrandsColumn } from '@/features/admin/components/vehicles/BrandsColumn';
import { GenerationsColumn } from '@/features/admin/components/vehicles/GenerationsColumn';
import { ModelsColumn } from '@/features/admin/components/vehicles/ModelsColumn';

export function AdminVehiclesTab() {
  const [selectedBrandId, setSelectedBrandId] = useState('');
  const [selectedModelId, setSelectedModelId] = useState('');

  return (
    <div className="grid grid-cols-1 gap-5 lg:grid-cols-3">
      <BrandsColumn
        selectedBrandId={selectedBrandId}
        onSelectBrand={(brandId) => {
          setSelectedBrandId(brandId);
          setSelectedModelId('');
        }}
      />
      <ModelsColumn
        brandId={selectedBrandId}
        selectedModelId={selectedModelId}
        onSelectModel={setSelectedModelId}
      />
      <GenerationsColumn modelId={selectedModelId} />
    </div>
  );
}
