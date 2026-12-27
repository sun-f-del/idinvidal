import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { SeoService } from '../../core/seo.service';
import { CvDownload } from '../../shared/cv-download';
import { LoadMessage } from '../../shared/load-message';
import { PageNav, PageSection } from '../../shared/page-nav';
import { PeriodPipe } from '../../shared/period.pipe';
import { Timeline } from '../../shared/timeline/timeline';
import { Qualifications } from './qualifications';

@Component({
  selector: 'app-experience',
  imports: [CvDownload, LoadMessage, PageNav, PeriodPipe, Qualifications, RouterLink, Timeline],
  template: `
    <h1>經歷</h1>
    <app-cv-download class="wide-only" />
    <app-page-nav class="sections" [sections]="sections()" />
    @let s = state();
    @if (s.status === 'ready') {
      @if (s.data.experiences.length) {
        <app-timeline [experiences]="s.data.experiences" [projects]="s.data.projects" />
        <h2 id="work" tabindex="-1" class="kelly-heading">經歷說明</h2>
      }
      @for (item of s.data.experiences; track item.id) {
        <article class="entry resume-item" data-aos="fade-up">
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
    <app-qualifications [state]="qualifications()" />
  `,
  styles: `
    .sections {
      margin-top: 1rem;
    }
  `,
})
export class Experience {
  private readonly content = inject(ContentService);
  protected readonly state = loadContent({
    key: 'experience',
    request: () =>
      forkJoin({
        experiences: this.content.getExperiences(),
        projects: this.content.getProjects(),
      }),
  });
  protected readonly qualifications = loadContent({
    key: 'qualifications',
    request: () => this.content.getQualifications(),
  });

  /** 只列出有內容的段落。 */
  protected readonly sections = computed<PageSection[]>(() => {
    const work = this.state();
    const other = this.qualifications();
    const data = other.status === 'ready' ? other.data : undefined;
    return [
      { id: 'work', label: '經歷說明', count: work.status === 'ready' ? work.data.experiences.length : 0 },
      { id: 'education', label: '學歷', count: data?.educations.length },
      { id: 'certification', label: '證照', count: data?.certifications.length },
      { id: 'language', label: '語言能力', count: data?.languages.length },
    ].filter((x) => x.count);
  });

  constructor() {
    inject(SeoService).setPage({
      title: '經歷',
      description: '歷年工作經歷、負責內容、具體成果與相關專案，以及學歷、證照與語言能力。',
      path: '/experience',
    });
  }
}
