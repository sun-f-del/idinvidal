import { Component, input } from '@angular/core';

/** 載入中、找不到與失敗時的共用訊息。建置檢查以 data-load-status 判斷頁面是否缺少內容。 */
@Component({
  selector: 'app-load-message',
  host: { '[attr.data-load-status]': 'status()' },
  template: `
    @switch (status()) {
      @case ('loading') {
        <div class="placeholder">
          <span class="visually-hidden" role="status">載入中…</span>
          @for (width of ['40%', '90%', '75%', '30%', '85%', '60%']; track $index) {
            <div class="skeleton" [style.width]="width"></div>
          }
        </div>
      }
      @case ('notFound') {
        <p class="alert warning">{{ notFoundText() }}</p>
      }
      @case ('error') {
        <p class="alert danger" role="alert">資料載入失敗，請稍後再試。</p>
      }
    }
  `,
  styles: `
    /* 延遲出現，載入很快時不會閃一下 */
    .placeholder {
      max-width: 42rem;
      padding-block: 1.25rem;
      animation: appear 0.15s 0.2s backwards;
    }

    .skeleton {
      height: 1rem;
      margin-bottom: 0.875rem;
    }

    .skeleton:nth-of-type(3n + 1) {
      height: 1.5rem;
    }

    @keyframes appear {
      from {
        opacity: 0;
      }
    }
  `,
})
export class LoadMessage {
  readonly status = input.required<string>();
  readonly notFoundText = input('找不到這筆資料。');
}
