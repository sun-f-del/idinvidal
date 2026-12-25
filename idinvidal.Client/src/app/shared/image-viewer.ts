import { Component, ElementRef, Injector, afterNextRender, computed, inject, input, signal, viewChild } from '@angular/core';

/** 圖片縮圖，點選後在頁面內放大。沒有 JavaScript 時會直接開啟原圖。 */
@Component({
  selector: 'app-image-viewer',
  template: `
    <figure>
      <a [href]="url()" [class.loading]="!loaded()" [attr.aria-label]="'放大：' + caption()" (click)="open($event)">
        <img
          #thumbnail
          [src]="url()"
          [alt]="caption()"
          loading="lazy"
          (load)="loaded.set(true)"
          (error)="loaded.set(true)"
        />
      </a>
      <figcaption>{{ caption() }}</figcaption>
    </figure>

    <dialog #dialog [attr.aria-label]="caption()" (close)="zoom.set(1)">
      <div class="bar">
        <span role="status">{{ zoomPercent() }}</span>
        <!-- 以 aria-disabled 取代 disabled，鍵盤焦點才不會消失 -->
        <button type="button" [attr.aria-disabled]="zoom() <= 1" (click)="zoomTo(zoom() / step)">縮小</button>
        <button type="button" [attr.aria-disabled]="zoom() >= maxZoom()" (click)="zoomTo(zoom() * step)">放大</button>
        <button type="button" [attr.aria-disabled]="zoom() === 1" (click)="zoomTo(1)">還原</button>
        <button type="button" (click)="dialog.close()">關閉</button>
      </div>
      <div #canvas class="canvas" tabindex="0" role="group" [attr.aria-label]="caption()">
        <img
          #full
          [src]="url()"
          [alt]="caption()"
          [class.zoomed]="zoom() > 1"
          [style.width.px]="zoom() > 1 ? fitWidth() * zoom() : null"
          loading="lazy"
        />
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

    /* 沒有 JavaScript 時無法得知是否載入完成，因此不顯示 */
    @media (scripting: enabled) {
      a.loading {
        width: min(100%, 24rem);
        min-height: 12rem;
        background: var(--rule);
        animation: pulse 1.4s ease-in-out infinite;
      }

      a.loading img {
        opacity: 0;
      }
    }

    @keyframes pulse {
      50% {
        opacity: 0.45;
      }
    }

    @media (prefers-reduced-motion: reduce) {
      a.loading {
        animation: none;
      }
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
      flex-wrap: wrap;
      align-items: center;
      justify-content: flex-end;
      gap: 0.75rem;
      padding: 0.75rem 1.25rem;
      border-bottom: 1px solid var(--rule);
    }

    button {
      min-height: 2.75rem;
      padding: 0.375rem 1rem;
      border: 1px solid var(--ink-muted);
      border-radius: 4px;
      background: none;
      color: inherit;
      font: inherit;
      cursor: pointer;
    }

    button[aria-disabled='true'] {
      border-color: var(--rule);
      color: var(--ink-muted);
      cursor: default;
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

    .canvas img.zoomed {
      flex: none;
      max-width: none;
      max-height: none;
    }
  `,
})
export class ImageViewer {
  readonly url = input.required<string>();
  readonly caption = input.required<string>();

  protected readonly step = 1.5;
  /** 相對於「符合畫面」的倍率。 */
  protected readonly zoom = signal(1);
  protected readonly maxZoom = signal(4);
  protected readonly fitWidth = signal(0);
  protected readonly zoomPercent = computed(() => `${Math.round(this.zoom() * 100)}%`);
  protected readonly loaded = signal(false);
  private readonly thumbnail = viewChild.required<ElementRef<HTMLImageElement>>('thumbnail');
  private readonly dialogElement = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');
  private readonly canvas = viewChild.required<ElementRef<HTMLElement>>('canvas');
  private readonly full = viewChild.required<ElementRef<HTMLImageElement>>('full');
  private readonly injector = inject(Injector);

  constructor() {
    // 預渲染的圖片可能在程式啟動前就已載入，不會再觸發 load
    afterNextRender(() => {
      if (this.thumbnail().nativeElement.complete) {
        this.loaded.set(true);
      }
    });
  }

  protected zoomTo(target: number): void {
    const image = this.full().nativeElement;
    const canvas = this.canvas().nativeElement;
    const current = this.zoom();
    if (current === 1) {
      if (!image.clientWidth) {
        return;
      }
      this.fitWidth.set(image.clientWidth);
      // 大圖至少可以放大到原始大小
      this.maxZoom.set(Math.max(4, image.naturalWidth / image.clientWidth));
    }

    const next = Math.min(this.maxZoom(), Math.max(1, target));
    if (next === current) {
      return;
    }

    // 縮放後維持原本看的位置
    const x = (canvas.scrollLeft + canvas.clientWidth / 2) / canvas.scrollWidth;
    const y = (canvas.scrollTop + canvas.clientHeight / 2) / canvas.scrollHeight;
    this.zoom.set(next);
    afterNextRender(
      () => {
        canvas.scrollLeft = x * canvas.scrollWidth - canvas.clientWidth / 2;
        canvas.scrollTop = y * canvas.scrollHeight - canvas.clientHeight / 2;
      },
      { injector: this.injector },
    );
  }

  protected open(event: MouseEvent): void {
    // 保留以新分頁開啟的操作
    if (event.ctrlKey || event.metaKey || event.shiftKey) {
      return;
    }
    event.preventDefault();
    this.dialogElement().nativeElement.showModal();
  }
}
