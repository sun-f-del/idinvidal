import { Component, ElementRef, input, signal, viewChild } from '@angular/core';

/** 圖片縮圖，點選後在頁面內放大。沒有 JavaScript 時會直接開啟原圖。 */
@Component({
  selector: 'app-image-viewer',
  template: `
    <figure>
      <a [href]="url()" [attr.aria-label]="'放大：' + caption()" (click)="open($event)">
        <img [src]="url()" [alt]="caption()" loading="lazy" />
      </a>
      <figcaption>{{ caption() }}</figcaption>
    </figure>

    <dialog #dialog [attr.aria-label]="caption()" (close)="actualSize.set(false)">
      <div class="bar">
        <button type="button" (click)="actualSize.set(!actualSize())">
          {{ actualSize() ? '符合畫面' : '原始大小' }}
        </button>
        <button type="button" (click)="dialog.close()">關閉</button>
      </div>
      <div class="canvas" tabindex="0" role="group" [attr.aria-label]="caption()">
        <img [src]="url()" [alt]="caption()" [class.actual]="actualSize()" loading="lazy" />
      </div>
    </dialog>
  `,
  styles: `
    figure {
      margin: 0 0 1.25rem;
    }

    a {
      display: block;
      width: fit-content;
      max-width: 100%;
      border: 1px solid var(--rule);
      cursor: zoom-in;
    }

    img {
      display: block;
      max-width: 100%;
      background: #fff;
    }

    a img {
      max-height: 24rem;
    }

    figcaption {
      margin-top: 0.375rem;
      color: var(--ink-muted);
    }

    dialog {
      width: 100vw;
      height: 100dvh;
      max-width: none;
      max-height: none;
      padding: 0;
      border: 0;
      background: var(--surface);
      color: var(--ink);
    }

    dialog[open] {
      display: flex;
      flex-direction: column;
    }

    .bar {
      display: flex;
      justify-content: flex-end;
      gap: 0.75rem;
      padding: 0.75rem 1.25rem;
      border-bottom: 1px solid var(--rule);
    }

    button {
      padding: 0.375rem 1rem;
      border: 1px solid var(--ink-muted);
      border-radius: 4px;
      background: none;
      color: inherit;
      font: inherit;
      cursor: pointer;
    }

    .canvas {
      display: flex;
      flex: 1;
      min-height: 0;
      overflow: auto;
      outline-offset: -3px;
    }

    .canvas img {
      margin: auto;
      max-height: 100%;
    }

    .canvas img.actual {
      flex: none;
      max-width: none;
      max-height: none;
    }
  `,
})
export class ImageViewer {
  readonly url = input.required<string>();
  readonly caption = input.required<string>();

  protected readonly actualSize = signal(false);
  private readonly dialogElement = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  protected open(event: MouseEvent): void {
    // 保留以新分頁開啟的操作
    if (event.ctrlKey || event.metaKey || event.shiftKey) {
      return;
    }
    event.preventDefault();
    this.dialogElement().nativeElement.showModal();
  }
}
