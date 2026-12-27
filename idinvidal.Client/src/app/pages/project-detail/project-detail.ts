import { Component, computed, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { ProjectDetail, ProjectDocument } from '../../core/models';
import { SeoService } from '../../core/seo.service';
import { skillAnchor } from '../../shared/skill-anchor';
import { LoadMessage } from '../../shared/load-message';
import { ImageViewer, ViewerImage } from '../../shared/image-viewer';
import { PageNav, PageSection } from '../../shared/page-nav';
import { LongText } from '../../shared/long-text';
import { MonthPipe, PeriodPipe } from '../../shared/period.pipe';

@Component({
  selector: 'app-project-detail',
  imports: [ImageViewer, LoadMessage, LongText, MonthPipe, PageNav, PeriodPipe, RouterLink],
  templateUrl: './project-detail.html',
  styles: `
    .entry {
      align-items: baseline;
    }

    .entry h2 {
      margin: 0;
      font-size: 1.375rem;
    }

    .facts {
      display: flex;
      flex-wrap: wrap;
      gap: 0.75rem 2.5rem;
      margin: 1.5rem 0;
      padding-block: 1rem;
      border-block: 1px solid var(--rule);
    }

    .result {
      max-width: 48rem;
      margin-top: 1.5rem;
      padding: 1rem 1.5rem;
      border-left: 4px solid var(--accent);
      border-radius: 4px;
      background: var(--surface-hover);
    }

    .result h2 {
      margin: 0 0 0.25rem;
      font-size: 1.375rem;
    }

    .result p {
      margin: 0;
    }

    .screens {
      margin-top: 2.5rem;
    }

    .screens h2 {
      margin: 0 0 0.75rem;
      font-size: 1.375rem;
    }

    .grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(min(100%, max(18rem, 40%)), 1fr));
      gap: 0.5rem 1.5rem;
    }

    /* 只有一張時縮小，下方的說明才不會被推得太遠 */
    .grid > :only-child {
      max-width: 42rem;
    }

    .details {
      margin-top: 2.5rem;
    }

    .neighbors {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(min(100%, 16rem), 1fr));
      gap: 1rem;
      margin-top: 2.5rem;
    }

    .neighbors a {
      padding: 1rem;
      border: 1px solid var(--rule);
      border-radius: 4px;
      font-weight: 700;
      text-decoration: none;
    }

    @media (hover: hover) {
      .neighbors a:hover {
        border-color: var(--accent);
      }
    }

    .neighbors a:active {
      background: var(--surface-pressed);
    }

    .neighbors .next {
      text-align: right;
    }

    .neighbors span {
      display: block;
      font-weight: 400;
    }

    @media print {
      .neighbors {
        display: none;
      }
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
      padding-block: 0.75rem;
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

    .improvement dl {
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
    Screenshot: '系統畫面',
  };

  protected readonly anchor = skillAnchor;
  protected readonly state;
  private readonly projects = loadContent({
    key: 'projects',
    request: () => this.content.getProjects(),
  });

  /** 依專案列表的順序。載入失敗時不顯示，不影響本頁內容。 */
  protected readonly neighbors = computed(() => {
    const s = this.projects();
    const list = s.status === 'ready' ? s.data : [];
    const index = list.findIndex((x) => x.slug === this.slug);
    return index < 0 ? {} : { previous: list[index - 1], next: list[index + 1] };
  });

  constructor() {
    this.seo.setPage({ title: '專案', description: '專案說明。', path: this.path });
    this.state = loadContent({
      key: `project:${this.slug}`,
      request: () => this.content.getProject(this.slug),
      onReady: (project) => this.describe(project),
      onNotFound: () =>
        this.seo.setPage({
          title: '找不到專案',
          description: '找不到這個專案。',
          path: this.path,
          noIndex: true,
        }),
    });
  }

  private describe(project: ProjectDetail): void {
    const image = this.screenshots(project)[0]?.url;
    const url = this.seo.urlOf(this.path);
    this.seo.setPage({
      title: project.title,
      description: project.summary,
      path: this.path,
      structuredData: (person) => ({
        '@context': 'https://schema.org',
        '@type': 'CreativeWork',
        '@id': url,
        url,
        name: project.title,
        description: project.summary,
        inLanguage: 'zh-Hant',
        image: image && this.seo.urlOf(image),
        keywords: project.skills.length ? project.skills.map((s) => s.name) : undefined,
        author: person,
      }),
    });
  }

  protected screenshots(project: ProjectDetail): ViewerImage[] {
    return project.documents
      .filter((d) => d.kind === 'Screenshot')
      .map((d) => ({ url: d.url, caption: d.title, description: d.description }));
  }

  /** 只列出有內容的段落，順序與頁面相同。 */
  protected sections(project: ProjectDetail): PageSection[] {
    return [
      { id: 'result', label: '成果', show: true },
      { id: 'screens', label: '系統畫面', show: this.screenshots(project).length },
      { id: 'problem', label: '問題', show: true },
      { id: 'solution', label: '做法', show: true },
      { id: 'skills', label: '使用技能', show: project.skills.length },
      { id: 'improvements', label: '改進紀錄', show: project.improvements.length },
      { id: 'reflection', label: '反思', show: !!project.reflection },
      { id: 'documents', label: '工程文件', show: this.documents(project).length },
    ].filter((x) => x.show);
  }

  protected skillNames(project: ProjectDetail): string {
    return project.skills.map((s) => s.name).join('、');
  }

  protected documents(project: ProjectDetail): ProjectDocument[] {
    return project.documents.filter((d) => d.kind !== 'Screenshot');
  }

  protected size(bytes: number): string {
    return bytes < 1024 * 1024 ? `${Math.ceil(bytes / 1024)} KB` : `${(bytes / 1024 / 1024).toFixed(1)} MB`;
  }
}
