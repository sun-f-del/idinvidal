import { Component, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { ProjectDocument } from '../../core/models';
import { SeoService } from '../../core/seo.service';
import { skillAnchor } from '../../shared/skill-anchor';
import { LoadMessage } from '../../shared/load-message';
import { ImageViewer } from '../../shared/image-viewer';
import { LongText } from '../../shared/long-text';
import { MonthPipe, PeriodPipe } from '../../shared/period.pipe';

@Component({
  selector: 'app-project-detail',
  imports: [ImageViewer, LoadMessage, LongText, MonthPipe, PeriodPipe, RouterLink],
  templateUrl: './project-detail.html',
  styles: `
    .entry h2 {
      margin: 0;
      font-size: 1.0625rem;
    }

    .details {
      margin-top: 2.5rem;
    }

    .improvement {
      max-width: 42rem;
      padding-block: 0;
    }

    .improvement + .improvement {
      margin-top: 0.75rem;
    }

    summary {
      min-height: 2.75rem;
      padding-block: 0.625rem;
      cursor: pointer;
    }

    summary h3 {
      display: inline;
      margin-right: 0.75rem;
      color: var(--accent);
    }

    /* 列印時顯示全部內容 */
    @media print {
      details::details-content {
        display: block;
        content-visibility: visible;
      }
    }

    dl {
      padding-bottom: 0.75rem;
      display: grid;
      grid-template-columns: 3rem 1fr;
      gap: 0.25rem 1rem;
      margin: 0;
    }

    dt {
      color: var(--ink-muted);
    }

    dd {
      min-width: 0;
      margin: 0;
    }
  `,
})
export class ProjectDetailPage {
  private readonly content = inject(ContentService);
  private readonly seo = inject(SeoService);
  private readonly slug = inject(ActivatedRoute).snapshot.paramMap.get('slug')!;
  private readonly path = `/projects/${this.slug}`;

  protected readonly kindNames: Record<ProjectDocument['kind'], string> = {
    Requirement: '需求文件',
    Diagram: '流程圖',
    TestEvidence: '測試證據',
    Other: '其他',
  };

  protected readonly anchor = skillAnchor;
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

  protected size(bytes: number): string {
    return bytes < 1024 * 1024 ? `${Math.ceil(bytes / 1024)} KB` : `${(bytes / 1024 / 1024).toFixed(1)} MB`;
  }
}
