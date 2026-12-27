import {
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  booleanAttribute,
  computed,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { srcsetOf } from './image-sizes';

export interface ViewerImage {
  url: string;
  caption: string;
  description?: string | null;
}

/** 圖片縮圖，點選後在頁面內放大。沒有 JavaScript 時會直接開啟原圖。 */
@Component({
  selector: 'app-image-viewer',
  template: `
    <figure>
      <a [href]="url()" [class.loading]="!loaded() && !priority()" [class.cover]="cover()" [attr.aria-label]="'放大：' + caption()" (click)="open($event)">
        <img
          #thumbnail
          [attr.loading]="priority() ? 'eager' : 'lazy'"
          [attr.fetchpriority]="priority() ? 'high' : null"
          [attr.srcset]="cover() ? srcset(url()) : null"
          [attr.sizes]="cover() ? '(max-width: 48rem) 100vw, 42rem' : null"
          [src]="url()"
          [alt]="caption()"
          (load)="loaded.set(true)"
          (error)="loaded.set(true)"
        />
      </a>
      <figcaption [class.titled]="cover() || description()">
        {{ caption() }}
        @if (description()) {
          <span class="description">{{ description() }}</span>
        }
      </figcaption>
    </figure>

    <!-- eslint-disable-next-line @angular-eslint/template/interactive-supports-focus -- native dialog 開啟時瀏覽器會自動管理焦點 -->
    <dialog #dialog [attr.aria-label]="current().caption" (close)="zoom.set(1)" (keydown)="onKey($event)">
      <div class="bar">
        @if (images().length > 1) {
          <span class="title" role="status">{{ position() }} {{ current().caption }}</span>
          <span class="pager">
            <button type="button" [attr.aria-disabled]="index() === 0" (click)="show(index() - 1)">上一張</button>
            <button type="button" [attr.aria-disabled]="index() === images().length - 1" (click)="show(index() + 1)">
              下一張
            </button>
          </span>
        }
        <span role="status">{{ zoomPercent() }}</span>
        <!-- 以 aria-disabled 取代 disabled，鍵盤焦點才不會消失 -->
        <button type="button" [attr.aria-disabled]="zoom() <= 1" (click)="zoomTo(zoom() / step)">縮小</button>
        <button type="button" [attr.aria-disabled]="zoom() >= maxZoom()" (click)="zoomTo(zoom() * step)">放大</button>
        <button type="button" [attr.aria-disabled]="zoom() === 1" (click)="zoomTo(1)">還原</button>
        <button type="button" (click)="dialog.close()">關閉</button>
      </div>
      <div #canvas class="canvas" tabindex="0" role="group" [attr.aria-label]="current().caption">
        <img
          #full
          [src]="current().url"
          [alt]="current().caption"
          [class.zoomed]="zoom() > 1"
          [style.width.px]="zoom() > 1 ? fitWidth() * zoom() : null"
          loading="lazy"
        />
      </div>
    </dialog>
  `,
  styles: `
    figure {
      margin: 0 0 1.5rem;
    }

    a {
      display: block;
      width: fit-content;
      max-width: 100%;
      border: 1px solid var(--rule);
      border-radius: 4px;
      overflow: hidden;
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

    /* 並排時裁成相同比例，完整內容在放大後顯示 */
    a.cover,
    a.cover img {
      width: 100%;
    }

    a.cover img {
      aspect-ratio: 16 / 10;
      max-height: none;
      object-fit: cover;
      object-position: top;
    }

    figcaption {
      margin-top: 0.5rem;
      color: var(--ink-muted);
    }

    figcaption.titled {
      color: var(--ink);
      font-weight: 700;
    }

    .description {
      display: block;
      color: var(--ink-muted);
      font-weight: 400;
    }

    .title {
      flex: 1 1 12rem;
    }

    .pager {
      display: flex;
      gap: 0.75rem;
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
      padding: 0.75rem 1rem;
      border-bottom: 1px solid var(--rule);
    }

    button {
      min-height: 2.75rem;
      padding: 0.25rem 1rem;
      border: 1px solid var(--ink-muted);
      border-radius: 4px;
      background: none;
      color: inherit;
      font: inherit;
      cursor: pointer;
    }

    @media (hover: hover) {
      button:hover {
        background: var(--surface-hover);
      }
    }

    button:active {
      background: var(--surface-pressed);
    }

    button[aria-disabled='true'] {
      border-color: var(--rule);
      background: none;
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
  // 只用於寬度由版面決定的圖片，否則較小的原圖會被放大
  protected readonly srcset = srcsetOf;
  readonly url = input.required<string>();
  readonly caption = input.required<string>();
  readonly description = input<string | null>();
  /** 裁成固定比例，用於多張並排。 */
  readonly cover = input(false, { transform: booleanAttribute });
  /** 頁面上方的主要圖片：優先載入，不等程式啟動就顯示。 */
  readonly priority = input(false, { transform: booleanAttribute });
  /** 放大後可用上一張、下一張瀏覽的圖片，需包含自己。 */
  readonly group = input<ViewerImage[]>([]);

  protected readonly images = computed<ViewerImage[]>(() =>
    this.group().length ? this.group() : [{ url: this.url(), caption: this.caption() }],
  );
  protected readonly index = signal(0);
  protected readonly current = computed(() => this.images()[this.index()] ?? this.images()[0]);
  protected readonly position = computed(() => `${this.index() + 1} / ${this.images().length}`);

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

  protected show(index: number): void {
    if (index >= 0 && index < this.images().length) {
      this.zoom.set(1);
      this.index.set(index);
    }
  }

  protected onKey(event: KeyboardEvent): void {
    // 放大後方向鍵用來捲動圖片
    if (this.zoom() > 1 || event.altKey || event.ctrlKey || event.metaKey) {
      return;
    }
    if (event.key === 'ArrowLeft') {
      this.show(this.index() - 1);
    } else if (event.key === 'ArrowRight') {
      this.show(this.index() + 1);
    }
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
    this.show(this.images().findIndex((x) => x.url === this.url()));
    this.dialogElement().nativeElement.showModal();
  }
}
