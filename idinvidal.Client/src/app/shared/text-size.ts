import { Component, afterNextRender, signal } from '@angular/core';

/** 與 index.html 的指令碼共用：該處在畫面出現前先套用，避免文字大小閃動。 */
const STORAGE_KEY = 'text-size';

/** 調整整個網站的文字大小。以百分比設定，仍會跟隨瀏覽器的字級設定。 */
@Component({
  selector: 'app-text-size',
  template: `
    <div class="row" role="group" aria-labelledby="text-size-label">
      <span id="text-size-label">文字大小</span>
      <div class="sizes">
        @for (size of sizes; track size.percent) {
          <button type="button" [attr.aria-pressed]="percent() === size.percent" (click)="select(size.percent)">
            {{ size.name }}
          </button>
        }
      </div>
    </div>
  `,
  styles: `
    .row {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: flex-end;
      gap: 0 0.75rem;
      padding-top: 0.25rem;
    }

    .sizes {
      display: flex;
      gap: 0.25rem;
    }

    span {
      color: var(--ink-muted);
    }

    button {
      min-width: 2.75rem;
      min-height: 2.75rem;
      padding: 0.25rem 0.75rem;
      border: 1px solid transparent;
      border-radius: 4px;
      background: none;
      color: var(--accent);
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

    button[aria-pressed='true'] {
      border-color: var(--accent);
      font-weight: 700;
    }

    /* 沒有 JavaScript 時按鈕無作用，因此不顯示 */
    @media (scripting: none) {
      .row {
        display: none;
      }
    }
  `,
})
export class TextSize {
  protected readonly sizes = [
    { name: '標準', percent: 100 },
    { name: '大', percent: 125 },
    { name: '特大', percent: 150 },
  ];
  protected readonly percent = signal(100);

  constructor() {
    // 預渲染時不知道使用者的選擇，啟動後再讀取
    afterNextRender(() => {
      const saved = parseInt(document.documentElement.style.fontSize, 10);
      if (this.sizes.some((size) => size.percent === saved)) {
        this.percent.set(saved);
      }
    });
  }

  protected select(percent: number): void {
    this.percent.set(percent);
    document.documentElement.style.fontSize = percent === 100 ? '' : `${percent}%`;
    try {
      localStorage.setItem(STORAGE_KEY, String(percent));
    } catch {
      // 瀏覽器禁止儲存時，只在這次瀏覽有效
    }
  }
}
