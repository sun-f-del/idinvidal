import { afterNextRender, afterRenderEffect, Component, computed, ElementRef, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import type IsotopeType from 'isotope-layout';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { SeoService } from '../../core/seo.service';
import { srcsetOf } from '../../shared/image-sizes';
import { LoadMessage } from '../../shared/load-message';
import { PeriodPipe } from '../../shared/period.pipe';

@Component({
  selector: 'app-projects',
  imports: [LoadMessage, PeriodPipe, RouterLink],
  template: `
    <h1>專案</h1>
    @let s = state();
    @if (s.status === 'ready') {
      <div class="portfolio">
        @if (s.data.length > 3 || skill()) {
          <div class="filter" data-aos="fade-up">
            <ul class="portfolio-filters" role="list">
              <li>
                <button type="button" [class.filter-active]="!skill()" [attr.aria-pressed]="!skill()" (click)="filter('')">全部</button>
              </li>
              @for (option of options(); track option.name) {
                <li>
                  <button
                    type="button"
                    [class.filter-active]="option.name === skill()"
                    [attr.aria-pressed]="option.name === skill()"
                    (click)="filter(option.name)"
                  >
                    {{ option.name }}（{{ option.count }}）
                  </button>
                </li>
              }
            </ul>
            <span class="muted" role="status">共 {{ visible().size }} 個專案</span>
          </div>
        }
        <div class="row gy-4 isotope-container" #grid data-aos="fade-up" data-aos-delay="100">
          @for (project of s.data; track project.slug) {
            <!-- 以 hidden 隱藏而不移除，預先產生的 HTML 才能與瀏覽器一致；Isotope 只負責篩選後的動畫排列 -->
            <article class="col-lg-4 col-md-6 isotope-item" [hidden]="!visible().has(project.slug)">
              <div class="entry soft-card">
                @if (project.thumbnailUrl; as url) {
                  <!-- 標題已有相同連結，圖片不重複給報讀器與鍵盤 -->
                  <a [routerLink]="['/projects', project.slug]" class="thumbnail" tabindex="-1" aria-hidden="true">
                    @let first = project.slug === firstImage();
                    <img
                      class="screen"
                      [attr.loading]="first ? 'eager' : 'lazy'"
                      [attr.fetchpriority]="first ? 'high' : null"
                      [attr.srcset]="srcset(url)"
                      sizes="(max-width: 40rem) 100vw, 22rem"
                      [src]="url"
                      alt=""
                    />
                  </a>
                }
                <p class="muted">{{ project | period }}{{ project.isFeatured ? '｜精選' : '' }}</p>
                <h2 class="project-title">
                  <a [routerLink]="['/projects', project.slug]">{{ project.title }}</a>
                </h2>
                <p class="muted">{{ project.role }}</p>
                <p class="text">{{ project.summary }}</p>
                @if (project.skills.length) {
                  <p class="muted">使用技能：{{ project.skills.join('、') }}</p>
                }
              </div>
            </article>
          } @empty {
            <p>內容準備中。</p>
          }
        </div>
      </div>
    } @else {
      <app-load-message [status]="s.status" />
    }
  `,
  styles: `
    /* [hidden] 刻意不強制 display:none：沒有 JavaScript 時交給瀏覽器內建的 [hidden] 行為隱藏；
       Isotope 啟用後則由它自己依 filter 讀到的 hidden 屬性淡出/淡入，才會有動畫效果而不是瞬間消失。 */

    .filter {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0.5rem 0.75rem;
      margin-bottom: 1.5rem;
    }

    /* Kelly 的 .portfolio-filters 原本用純文字的 <li> 當按鈕，鍵盤無法操作；
       這裡改用真正的 <button>，樣式從 li 移到 button 上，視覺維持範本原樣 */
    .portfolio-filters {
      display: flex;
      flex-wrap: wrap;
      padding: 0;
      margin: 0;
      list-style: none;
    }

    .portfolio-filters li {
      margin: 0;
    }

    .portfolio-filters button {
      cursor: pointer;
      padding: 8px 20px 10px 20px;
      margin: 0 5px 5px 0;
      border: 0;
      border-radius: 50px;
      background: none;
      color: inherit;
      font: inherit;
      font-family: var(--heading-font);
      font-size: 15px;
      font-weight: 500;
      line-height: 1;
      transition: all 0.3s ease-in-out;
    }

    @media (hover: hover) {
      .portfolio-filters button:hover {
        color: var(--contrast-color);
        background-color: var(--accent-color);
      }
    }

    .portfolio-filters button.filter-active {
      color: var(--contrast-color);
      background-color: var(--accent-color);
    }

    /* 沒有 JavaScript 時無法篩選，直接顯示全部 */
    @media (scripting: none) {
      .filter {
        display: none;
      }
    }

    @media print {
      .filter {
        display: none;
      }
    }

    .isotope-item {
      margin-bottom: 1.5rem;
    }

    .entry.soft-card {
      height: 100%;
      display: flex;
      flex-direction: column;
    }

    .project-title {
      margin: 0 0 0.25rem;
      font-size: 1.25rem;
    }

    .thumbnail {
      display: block;
      margin-bottom: 1rem;
    }

    @media (hover: hover) {
      .thumbnail:hover .screen {
        border-color: var(--accent);
      }
    }
  `,
})
export class Projects {
  protected readonly srcset = srcsetOf;
  private readonly content = inject(ContentService);
  protected readonly state = loadContent({
    key: 'projects',
    request: () => this.content.getProjects(),
  });

  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly query = toSignal(this.route.queryParamMap);
  private readonly grid = viewChild<ElementRef<HTMLElement>>('grid');
  private readonly isotopeCtor = signal<typeof IsotopeType | undefined>(undefined);
  private iso?: IsotopeType;

  private readonly projects = computed(() => {
    const s = this.state();
    return s.status === 'ready' ? s.data : [];
  });

  /** 有使用到的技能，專案多的排前面。 */
  protected readonly options = computed(() => {
    const counts = new Map<string, number>();
    for (const name of this.projects().flatMap((x) => x.skills)) {
      counts.set(name, (counts.get(name) ?? 0) + 1);
    }
    return [...counts].map(([name, count]) => ({ name, count })).sort((a, b) => b.count - a.count);
  });

  /** 篩選條件放在網址，可以分享，也能用上一頁返回。不存在的技能視為全部。 */
  protected readonly skill = computed(() => {
    const name = this.query()?.get('skill') ?? '';
    return this.options().some((x) => x.name === name) ? name : '';
  });

  protected readonly visible = computed(() => {
    const skill = this.skill();
    return new Set(this.projects().filter((x) => !skill || x.skills.includes(skill)).map((x) => x.slug));
  });

  /** 畫面上第一張縮圖所屬的專案，圖片優先載入。 */
  protected readonly firstImage = computed(
    () => this.projects().find((x) => x.thumbnailUrl && this.visible().has(x.slug))?.slug,
  );

  protected filter(skill: string): void {
    this.router.navigate([], { relativeTo: this.route, queryParams: { skill: skill || null } });
  }

  constructor() {
    inject(SeoService).setPage({
      title: '專案',
      description: '參與過的專案：要解決的問題、採用的做法與成果。',
      path: '/projects',
    });

    // Isotope 只負責篩選後的排列動畫，篩選結果仍由上面的 visible()／[hidden] 決定，
    // 避免兩套篩選邏輯各自為政。延遲載入，SSR 與沒有 JavaScript 時維持原本的清單排列。
    afterNextRender(async () => {
      const { default: Isotope } = await import('isotope-layout');
      this.isotopeCtor.set(Isotope);
    });

    const filter = (item: HTMLElement) => !item.hasAttribute('hidden');

    afterRenderEffect(() => {
      this.visible();
      const Isotope = this.isotopeCtor();
      const el = this.grid()?.nativeElement;
      // 沒有項目時不需要排列，也避免在空容器上初始化
      if (!Isotope || !el || !el.querySelector('.isotope-item')) {
        return;
      }
      try {
        if (!this.iso) {
          this.iso = new Isotope(el, { itemSelector: '.isotope-item', layoutMode: 'fitRows', filter });
        } else {
          this.iso.arrange({ filter });
        }
      } catch (error) {
        // 排列動畫失敗不該讓整頁壞掉，退回成瀏覽器原生的 [hidden] 顯示/隱藏
        console.error('Isotope 排列失敗，退回原生篩選', error);
      }
    });
  }
}
