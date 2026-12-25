import { Component, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { SeoService } from '../../core/seo.service';
import { LoadMessage } from '../../shared/load-message';
import { PeriodPipe } from '../../shared/period.pipe';

@Component({
  selector: 'app-project-detail',
  imports: [LoadMessage, PeriodPipe, RouterLink],
  templateUrl: './project-detail.html',
  styles: `
    .entry h2 {
      margin: 0;
      font-size: 1.0625rem;
    }

    .details {
      margin-top: 2.5rem;
    }
  `,
})
export class ProjectDetailPage {
  private readonly content = inject(ContentService);
  private readonly seo = inject(SeoService);
  private readonly slug = inject(ActivatedRoute).snapshot.paramMap.get('slug')!;
  private readonly path = `/projects/${this.slug}`;

  protected readonly state;

  constructor() {
    this.seo.setPage({ title: '專案', description: '專案說明。', path: this.path });
    this.state = loadContent({
      key: `project:${this.slug}`,
      request: () => this.content.getProject(this.slug),
      onReady: (project) =>
        this.seo.setPage({ title: project.title, description: project.summary, path: this.path }),
      onNotFound: () =>
        this.seo.setPage({
          title: '找不到專案',
          description: '找不到這個專案。',
          path: this.path,
          noIndex: true,
        }),
    });
  }
}
