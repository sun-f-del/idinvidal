import { ViewportScroller } from '@angular/common';
import { Component, DestroyRef, ElementRef, afterNextRender, inject, input, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';

export interface PageSection {
  /** 段落標題的 id，標題需有 tabindex="-1" 才能接收焦點。 */
  id: string;
  label: string;
}

/** 長頁面的段落捷徑，捲動時固定在畫面上方並標示目前段落。只有一段時不顯示。 */
@Component({
  selector: 'app-page-nav',
  imports: [RouterLink],
  template: `
    @if (sections().length > 1) {
      <nav aria-label="本頁內容">
        @for (section of sections(); track section.id) {
          <a
            [routerLink]="[]"
            [fragment]="section.id"
            queryParamsHandling="preserve"
            [attr.aria-current]="section.id === current() ? 'true' : null"
            >{{ section.label }}</a
          >
        }
      </nav>
    }
  `,
  styles: `
    :host {
      display: block;
      position: sticky;
      top: 0;
      z-index: 1;
      background: var(--surface);
    }

    /* 項目太多時左右捲動，不換行，以免遮住內容 */
    nav {
      display: flex;
      gap: 1.5rem;
      margin-bottom: 1.5rem;
      border-bottom: 1px solid var(--rule);
      overflow-x: auto;
    }

    a {
      flex: none;
      padding: 0.5rem 0;
      border-bottom: 3px solid transparent;
      text-decoration: none;
      white-space: nowrap;
    }

    @media (hover: hover) {
      a:hover {
        border-bottom-color: var(--rule);
      }
    }

    a[aria-current] {
      border-bottom-color: var(--accent);
      color: var(--ink);
    }

    a:focus-visible {
      outline-offset: -3px;
    }

    @media print {
      :host {
        display: none;
      }
    }
  `,
})
export class PageNav {
  readonly sections = input.required<PageSection[]>();

  protected readonly current = signal('');
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  constructor() {
    const scroller = inject(ViewportScroller);
    const target = inject(ActivatedRoute).snapshot.fragment;
    const destroyRef = inject(DestroyRef);

    // 跳到段落時，標題不會被固定列遮住
    scroller.setOffset(() => [0, this.host.offsetHeight + 16]);
    destroyRef.onDestroy(() => scroller.setOffset([0, 16]));

    afterNextRender(() => {
      const update = () => this.current.set(this.findCurrent());
      window.addEventListener('scroll', update, { passive: true });
      destroyRef.onDestroy(() => window.removeEventListener('scroll', update));
      // 內容載入後才有標題，因此由這裡捲動到網址指定的段落
      if (this.sections().some((x) => x.id === target)) {
        scroller.scrollToAnchor(target!);
      }
      update();
    });
  }

  /** 最後一個已捲到固定列下方的段落；到達頁尾時為最後一段。 */
  private findCurrent(): string {
    const sections = this.sections();
    const limit = this.host.offsetHeight + 32;
    const passed = sections.filter(
      (x) => (document.getElementById(x.id)?.getBoundingClientRect().top ?? Infinity) <= limit,
    );
    const atEnd = window.scrollY > 0 && window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 2;
    return (atEnd ? sections : passed).at(-1)?.id ?? '';
  }
}
