import { Component, DestroyRef, ElementRef, afterNextRender, inject, input, signal, viewChild } from '@angular/core';

/** 收合時顯示的行數，與樣式的 max-height 相同。 */
const COLLAPSED_LINES = 6;
/** 只多出一兩行時直接全部顯示，不需要按鈕。 */
const SPARE_LINES = 2;

/** 很長的文字先顯示前幾行，按下按鈕再展開。預渲染與沒有 JavaScript 時顯示全文。 */
@Component({
  selector: 'app-long-text',
  host: { '[class.box]': 'long()' },
  template: `
    <div class="clip" [id]="id" [class.collapsed]="long() && !expanded()">
      <p #content class="text">{{ text() }}</p>
    </div>
    @if (long()) {
      <button type="button" class="more" [attr.aria-expanded]="expanded()" [attr.aria-controls]="id" (click)="toggle()">
        {{ expanded() ? '收合' : '展開全文' }}<span class="visually-hidden">：{{ label() }}</span>
      </button>
    }
  `,
  styles: `
    :host {
      display: block;
      max-width: 42rem;
    }

    .text {
      margin: 0;
    }

    .collapsed {
      max-height: calc(6 * 1.75em);
      overflow: hidden;
      mask-image: linear-gradient(#000 70%, transparent);
    }

    .more {
      min-height: 2.75rem;
      margin-top: 0.5rem;
      padding: 0.25rem 1rem;
      border: 1px solid var(--accent);
      border-radius: 4px;
      background: none;
      color: var(--accent);
      font: inherit;
      cursor: pointer;
    }

    .more:hover {
      background: var(--surface-hover);
    }

    @media print {
      .collapsed {
        max-height: none;
        mask-image: none;
      }

      .more {
        display: none;
      }
    }
  `,
})
export class LongText {
  private static count = 0;

  readonly text = input.required<string>();
  /** 內容名稱，讓報讀器分辨同一頁的多個按鈕。 */
  readonly label = input.required<string>();

  protected readonly id = `long-text-${LongText.count++}`;
  protected readonly long = signal(false);
  protected readonly expanded = signal(false);
  private readonly content = viewChild.required<ElementRef<HTMLElement>>('content');
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  constructor() {
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      const element = this.content().nativeElement;
      // 視窗或文字大小改變時重新判斷
      const observer = new ResizeObserver(() => {
        const lineHeight = parseFloat(getComputedStyle(element).lineHeight);
        this.long.set(element.offsetHeight > lineHeight * (COLLAPSED_LINES + SPARE_LINES) + 1);
      });
      observer.observe(element);
      destroyRef.onDestroy(() => observer.disconnect());
    });
  }

  protected toggle(): void {
    this.expanded.set(!this.expanded());
    // 從長文底部收合時，回到這段文字的開頭
    if (!this.expanded() && this.host.getBoundingClientRect().top < 0) {
      this.host.scrollIntoView();
    }
  }
}
