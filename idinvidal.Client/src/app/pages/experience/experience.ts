import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { SeoService } from '../../core/seo.service';
import { CV_URL } from '../../core/site';
import { LoadMessage } from '../../shared/load-message';
import { PeriodPipe } from '../../shared/period.pipe';
import { Timeline } from '../../shared/timeline/timeline';
import { Qualifications } from './qualifications';

@Component({
  selector: 'app-experience',
  imports: [LoadMessage, PeriodPipe, Qualifications, RouterLink, Timeline],
  template: `
    <h1>經歷</h1>
    <p class="wide-only"><a class="button outline" [href]="cvUrl" download>下載 PDF 履歷</a></p>
    @let s = state();
    @if (s.status === 'ready') {
      @if (s.data.experiences.length) {
        <app-timeline [experiences]="s.data.experiences" [projects]="s.data.projects" />
        <h2>經歷說明</h2>
      }
      @for (item of s.data.experiences; track item.id) {
        <article class="entry">
          <p class="muted">{{ item | period }}</p>
          <div>
            <h3>{{ item.companyName }}｜{{ item.jobTitle }}</h3>
            <p class="text">{{ item.summary }}</p>
            @if (item.achievements.length) {
              <ul>
                @for (achievement of item.achievements; track $index) {
                  <li>{{ achievement }}</li>
                }
              </ul>
            }
            @if (item.projects.length) {
              <p>
                相關專案：
                @for (project of item.projects; track project.slug) {
                  <a [routerLink]="['/projects', project.slug]">{{ project.title }}</a
                  >{{ $last ? '' : '、' }}
                }
              </p>
            }
          </div>
        </article>
      } @empty {
        <p>內容準備中。</p>
      }
    } @else {
      <app-load-message [status]="s.status" />
    }
    <app-qualifications />
  `,
})
export class Experience {
  protected readonly cvUrl = CV_URL;
  private readonly content = inject(ContentService);
  protected readonly state = loadContent({
    key: 'experience',
    request: () =>
      forkJoin({
        experiences: this.content.getExperiences(),
        projects: this.content.getProjects(),
      }),
  });

  constructor() {
    inject(SeoService).setPage({
      title: '經歷',
      description: '歷年工作經歷、負責內容、具體成果與相關專案，以及學歷、證照與語言能力。',
      path: '/experience',
    });
  }
}
