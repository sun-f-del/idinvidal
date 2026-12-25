import { Component, input } from '@angular/core';

/** 載入中、找不到與失敗時的共用訊息。 */
@Component({
  selector: 'app-load-message',
  template: `
    @switch (status()) {
      @case ('loading') {
        <p role="status">載入中…</p>
      }
      @case ('notFound') {
        <p>{{ notFoundText() }}</p>
      }
      @case ('error') {
        <p role="alert">資料載入失敗，請稍後再試。</p>
      }
    }
  `,
})
export class LoadMessage {
  readonly status = input.required<string>();
  readonly notFoundText = input('找不到這筆資料。');
}
