import { MotionConfig } from 'motion/react';

export function App() {
  return (
    <MotionConfig reducedMotion="user">
      <div className="flex min-h-screen items-center justify-center p-6">
        <h1 className="text-gold-gradient text-3xl font-extrabold">ProjectCars</h1>
      </div>
    </MotionConfig>
  );
}
