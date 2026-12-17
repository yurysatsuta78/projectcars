import { useEffect, useState } from 'react';
import { AnimatePresence, motion } from 'motion/react';
import { ArrowUp } from 'lucide-react';

const SCROLL_SHOW_THRESHOLD_PX = 360;

export function ScrollToTopButton() {
  const [visible, setVisible] = useState(false);

  useEffect(() => {
    function handleScroll() {
      setVisible(window.scrollY > SCROLL_SHOW_THRESHOLD_PX);
    }

    handleScroll();
    window.addEventListener('scroll', handleScroll, { passive: true });
    return () => window.removeEventListener('scroll', handleScroll);
  }, []);

  function scrollToTop() {
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  return (
    <AnimatePresence>
      {visible && (
        <motion.button
          key="scroll-to-top"
          type="button"
          onClick={scrollToTop}
          aria-label="Наверх"
          title="Наверх"
          initial={{ opacity: 0, y: 12, scale: 0.9 }}
          animate={{ opacity: 1, y: 0, scale: 1 }}
          exit={{ opacity: 0, y: 12, scale: 0.9 }}
          whileHover={{ y: -2 }}
          whileTap={{ scale: 0.94 }}
          transition={{ duration: 0.18, ease: 'easeOut' }}
          className="fixed right-4 bottom-5 z-30 flex h-10 w-10 cursor-pointer items-center justify-center rounded-full border border-gold-400/60 bg-ember-500/25 text-gold-200 shadow-[0_8px_24px_-4px_rgba(0,0,0,0.65),0_0_18px_-4px_var(--accent-thumb-shadow)] backdrop-blur-md transition-colors hover:border-gold-300 hover:bg-ember-500/35 hover:text-white focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ember-500/70 sm:right-6 sm:bottom-6"
        >
          <ArrowUp className="h-4 w-4" />
        </motion.button>
      )}
    </AnimatePresence>
  );
}
