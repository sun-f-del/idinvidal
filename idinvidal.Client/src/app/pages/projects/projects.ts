import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { SeoService } from '../../core/seo.service';
import { LoadMessage } from '../../shared/load-message';
import { PeriodPipe } from '../../shared/period.pipe';

@Component({
  selector: 'app-projects',
  imports: [LoadMessage, PeriodPipe, RouterLink],
  template: `
    <h1>專案</h1>
    @let s = state();
    @if (s.status === 'ready') {
      @for (project of s.data; track project.slug) {
        <article class="entry">
          <p class="muted">{{ project | period }}{{ project.isFeatured ? '｜精選' : '' }}</p>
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
        </article>
      } @empty {
        <p>內容準備中。</p>
      }
    } @else {
      <app-load-message [status]="s.status" />
    }
  `,
  styles: `
    .project-title {
      margin: 0;
      font-size: 1.25rem;
    }
  `,
})
export class Projects {
  private readonly content = inject(ContentService);
  protected readonly state = loadContent({
    key: 'projects',
    request: () => this.content.getProjects(),
  });

  constructor() {
    inject(SeoService).setPage({
      title: '專案',
      description: '參與過的專案：要解決的問題、採用的做法與成果。',
      path: '/projects',
    });
  }
}
