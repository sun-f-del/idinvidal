import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { ContentService } from '../core/content.service';
import { CV_URL } from '../core/site';

/** 下載公開版 PDF，產生期間顯示進度。沒有 JavaScript 時由瀏覽器直接下載。 */
@Component({
  selector: 'app-cv-download',
  template: `
    <a class="button outline" [href]="url" download [attr.aria-busy]="busy()" (click)="download($event)">
      @if (busy()) {
        <span class="spinner" aria-hidden="true"></span>
      }
      {{ busy() ? '產生中…' : label() }}
    </a>
    <span class="visually-hidden" role="status">{{ busy() ? '正在產生 PDF' : '' }}</span>
    <p class="error" role="alert">{{ error() }}</p>
  `,
  styles: `
    :host {
      display: block;
    }

    /* 文字改變時按鈕寬度不變 */
    .button {
      min-width: 10rem;
    }

    .error {
      margin: 0.375rem 0 0;
      color: var(--error);
    }

    .error:empty {
      display: none;
    }
  `,
})
export class CvDownload {
  readonly label = input('下載 PDF 履歷');

  private readonly content = inject(ContentService);
  protected readonly url = CV_URL;
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  protected download(event: MouseEvent): void {
    // 保留以新分頁開啟的操作
    if (event.ctrlKey || event.metaKey || event.shiftKey) {
      return;
    }
    event.preventDefault();
    if (this.busy()) {
      return;
    }
    this.busy.set(true);
    this.error.set('');
    this.content
      .getCv()
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: (response) =>
          save(response.body!, fileNameOf(response.headers.get('Content-Disposition')) ?? '履歷.pdf'),
        error: (error: unknown) =>
          this.error.set(
            error instanceof HttpErrorResponse && error.status === 429
              ? '下載次數過多，請一分鐘後再試。'
              : '下載失敗，請再按一次重試。',
          ),
      });
  }
}

/** 中文檔名放在 filename*，以 UTF-8 編碼。 */
export function fileNameOf(disposition: string | null): string | null {
  const encoded = /filename\*=UTF-8''([^;]+)/i.exec(disposition ?? '')?.[1];
  return encoded ? decodeURIComponent(encoded) : null;
}

function save(content: Blob, fileName: string): void {
  const url = URL.createObjectURL(content);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.click();
  // 等瀏覽器開始下載後再釋放
  setTimeout(() => URL.revokeObjectURL(url), 60_000);
}
