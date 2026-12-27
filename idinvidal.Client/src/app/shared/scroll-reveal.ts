import { DestroyRef, Injectable, afterNextRender, inject } from '@angular/core';

/**
 * 進場滑動效果（AOS）。內容大多是 API 載入後才出現，init 當下 DOM 還沒東西可觀察，
 * 所以用 MutationObserver 偵測後續新增的 [data-aos] 內容，重新整理一次。
 */
@Injectable({ providedIn: 'root' })
export class ScrollReveal {
  constructor() {
    const destroyRef = inject(DestroyRef);

    afterNextRender(async () => {
      let destroyed = false;
      destroyRef.onDestroy(() => (destroyed = true));

      const { default: AOS } = await import('aos');
      if (destroyed) {
        return;
      }

      AOS.init({
        duration: 600,
        easing: 'ease-in-out',
        once: true,
        mirror: false,
        disable: () => typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches,
      });

      let timer: ReturnType<typeof setTimeout> | undefined;
      const observer = new MutationObserver(() => {
        clearTimeout(timer);
        timer = setTimeout(() => AOS.refreshHard(), 150);
      });
      observer.observe(document.body, { childList: true, subtree: true });

      destroyRef.onDestroy(() => {
        clearTimeout(timer);
        observer.disconnect();
      });
    });
  }
}
