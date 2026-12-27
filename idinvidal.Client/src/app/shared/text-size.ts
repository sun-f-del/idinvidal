import { Component, afterNextRender, signal } from '@angular/core';

/** 與 index.html 的指令碼共用：該處在畫面出現前先套用，避免文字大小閃動。 */
const STORAGE_KEY = 'text-size';

/** 調整整個網站的文字大小。以百分比設定，仍會跟隨瀏覽器的字級設定。 */
@Component({
  selector: 'app-text-size',
  template: `
    <div class="text-size-group" role="group" aria-labelledby="text-size-label">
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
    .text-size-group {
      display: flex;
      align-items: center;
      gap: 0 0.5rem;
    }

    .sizes {
      display: flex;
      gap: 0.25rem;
    }

    span {
      color: var(--ink-muted);
      white-space: nowrap;
    }

    button {
      min-width: 2.25rem;
      min-height: 2.25rem;
      padding: 0.125rem 0.5rem;
      border: 1px solid transparent;
      border-radius: 4px;
      background: none;
      color: var(--accent);
      font: inherit;
      font-size: 0.875rem;
      cursor: pointer;
    }

    // 窄螢幕時跟 logo、選單按鈕擠在同一列，先收起文字說明，只留按鈕（label 仍留給螢幕報讀器）
    @media (max-width: 36rem) {
      #text-size-label {
        position: absolute;
        width: 1px;
        height: 1px;
        overflow: hidden;
        clip: rect(0, 0, 0, 0);
        white-space: nowrap;
      }

      button {
        min-width: 2rem;
        min-height: 2rem;
        padding: 0.125rem 0.375rem;
      }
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
      .text-size-group {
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
