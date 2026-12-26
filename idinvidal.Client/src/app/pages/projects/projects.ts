import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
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
      @if (s.data.length > 3 || skill()) {
        <div class="filter">
          <label for="skill">使用技能</label>
          <select id="skill" #select [value]="skill()" (change)="filter(select.value)">
            <option value="">全部</option>
            @for (option of options(); track option.name) {
              <option [value]="option.name" [selected]="option.name === skill()">{{ option.name }}（{{ option.count }}）</option>
            }
          </select>
          <span class="muted" role="status">共 {{ visible().size }} 個專案</span>
        </div>
      }
      @for (project of s.data; track project.slug) {
        <!-- 以 hidden 隱藏而不移除，預先產生的 HTML 才能與瀏覽器一致 -->
        <article class="entry" [hidden]="!visible().has(project.slug)">
          <p class="muted">{{ project | period }}{{ project.isFeatured ? '｜精選' : '' }}</p>
          <div class="row">
            <div>
              <h2 class="project-title">
                <a [routerLink]="['/projects', project.slug]">{{ project.title }}</a>
              </h2>
              <p class="muted">{{ project.role }}</p>
              <p class="text">{{ project.summary }}</p>
              @if (project.skills.length) {
                <p class="muted">使用技能：{{ project.skills.join('、') }}</p>
              }
            </div>
            @if (project.thumbnailUrl; as url) {
              <!-- 標題已有相同連結，圖片不重複給報讀器與鍵盤 -->
              <a [routerLink]="['/projects', project.slug]" class="thumbnail" tabindex="-1" aria-hidden="true">
                @let first = project.slug === firstImage();
                <img
                  class="screen"
                  [attr.loading]="first ? 'eager' : 'lazy'"
                  [attr.fetchpriority]="first ? 'high' : null"
                  [attr.srcset]="srcset(url)"
                  sizes="(max-width: 40rem) 100vw, 16rem"
                  [src]="url"
                  alt=""
                />
              </a>
            }
          </div>
        </article>
      } @empty {
        <p>內容準備中。</p>
      }
    } @else {
      <app-load-message [status]="s.status" />
    }
  `,
  styles: `
    [hidden] {
      display: none;
    }

    .filter {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0.5rem 0.75rem;
      margin-bottom: 1.5rem;
    }

    label {
      font-weight: 700;
    }

    select {
      max-width: 100%;
      min-height: 2.75rem;
      padding: 0.25rem 0.75rem;
      border: 1px solid var(--ink-muted);
      border-radius: 4px;
      background: var(--surface);
      color: var(--ink);
      font: inherit;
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

    .project-title {
      margin: 0;
      font-size: 1.25rem;
    }

    .row {
      display: flex;
      flex-wrap: wrap;
      gap: 0.75rem 1.5rem;
    }

    .row > div {
      flex: 1 1 18rem;
      min-width: 0;
    }

    .thumbnail {
      flex: 0 1 16rem;
    }

    @media (hover: hover) {
      .thumbnail:hover .screen {
        border-color: var(--accent);
      }
    }

    @container (max-width: 37.5rem) {
      .thumbnail {
        flex-basis: 100%;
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
  }
}
