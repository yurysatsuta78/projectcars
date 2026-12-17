import { Link } from 'react-router-dom';
import { Compass } from 'lucide-react';
import { Button, EmptyState } from '@/shared/ui';

export function NotFoundPage() {
  return (
    <div className="py-16">
      <EmptyState
        icon={<Compass className="h-7 w-7" />}
        title="Страница не найдена"
        description="Возможно, объявление было удалено или вы перешли по неверному адресу."
        action={
          <Link to="/">
            <Button variant="primary">В каталог</Button>
          </Link>
        }
      />
    </div>
  );
}
