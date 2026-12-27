import { Component, computed, effect, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { of } from 'rxjs';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { Highlight, HighlightType, JobLink, Profile, ProjectSummary, Skill, SkillCategory } from '../../core/models';
import { SeoService } from '../../core/seo.service';
import { SITE_NAME } from '../../core/site';
import { CvDownload } from '../../shared/cv-download';
import { srcsetOf } from '../../shared/image-sizes';
import { LoadMessage } from '../../shared/load-message';
import { LongText } from '../../shared/long-text';

const NO_OVERRIDE: JobLink = { headline: null, featuredProjectSlugs: [] };

@Component({
  selector: 'app-home',
  imports: [CvDownload, LoadMessage, LongText, RouterLink],
  templateUrl: './home.html',
  styleUrl: './home.scss',
})
export class Home {
  private readonly content = inject(ContentService);
  private readonly seo = inject(SeoService);
  private readonly jobSlug = inject(ActivatedRoute).snapshot.paramMap.get('jobSlug');
  private readonly path = this.jobSlug ? `/for/${this.jobSlug}` : '/';

  protected readonly sections: { type: HighlightType; title: string }[] = [
    { type: 'SuitableRole', title: '適合的職位' },
    { type: 'Value', title: '能帶來的價值' },
    { type: 'Strength', title: '優點' },
  ];

  protected readonly srcset = srcsetOf;
  protected readonly state = loadContent({
    key: 'profile',
    request: () => this.content.getProfile(),
  });
  // 分開載入，其中一項失敗時不影響個人資料
  protected readonly projects = loadContent({
    key: 'projects',
    request: () => this.content.getProjects(),
  });
  protected readonly skills = loadContent({
    key: 'skills',
    request: () => this.content.getSkills(),
  });
  // 依職缺網址調整標題與精選專案順序，找不到連結時維持原本內容
  protected readonly jobLink = loadContent({
    key: `job-link:${this.jobSlug ?? ''}`,
    request: () => (this.jobSlug ? this.content.getJobLink(this.jobSlug) : of(NO_OVERRIDE)),
  });

  protected readonly headlineOverride = computed(() => {
    const link = this.jobLink();
    return link.status === 'ready' ? link.data.headline : null;
  });

  constructor() {
    this.seo.setPage({
      title: SITE_NAME,
      description: '個人履歷：工作經歷、技能與專案。',
      path: this.path,
      noIndex: !!this.jobSlug,
    });
    effect(() => {
      const profile = this.state();
      const skills = this.skills();
      if (profile.status === 'ready') {
        this.describe(profile.data, skills.status === 'ready' ? this.withEvidence(skills.data) : []);
      }
    });
  }

  protected ofType(highlights: Highlight[], type: HighlightType): Highlight[] {
    return highlights.filter((h) => h.type === type);
  }

  /** 職缺連結有指定順序時，依該順序呈現；否則精選專案排在最前面。 */
  protected featuredOf(projects: ProjectSummary[]): ProjectSummary[] {
    const ordered = this.orderedByJobLink(projects);
    if (ordered) {
      return ordered;
    }
    const hero = this.heroOf(projects);
    const others = projects.filter((p) => p.isFeatured && p !== hero);
    return hero ? [hero, ...others] : others;
  }

  /** 頁首的代表專案：職缺連結指定順序中第一個有系統畫面的專案，否則是第一個有系統畫面的精選專案。 */
  protected heroOf(projects: ProjectSummary[]): ProjectSummary | undefined {
    const ordered = this.orderedByJobLink(projects);
    return (ordered ?? projects.filter((p) => p.isFeatured)).find((p) => p.thumbnailUrl);
  }

  /** 依職缺連結設定的順序排列專案，沒有設定時為 undefined。 */
  private orderedByJobLink(projects: ProjectSummary[]): ProjectSummary[] | undefined {
    const link = this.jobLink();
    if (link.status !== 'ready' || link.data.featuredProjectSlugs.length === 0) {
      return undefined;
    }
    const bySlug = new Map(projects.map((p) => [p.slug, p]));
    const ordered = link.data.featuredProjectSlugs.map((slug) => bySlug.get(slug)).filter((p) => !!p);
    return ordered.length ? ordered : undefined;
  }

  /** 只列出有專案佐證的技能，其餘在技能頁。 */
  protected withEvidence(categories: SkillCategory[]): Skill[] {
    return categories.flatMap((c) => c.skills).filter((s) => s.evidence.length);
  }

  private describe(profile: Profile, skills: Skill[]): void {
    const links = [profile.gitHubUrl, profile.linkedInUrl].filter(Boolean);
    const headline = this.headlineOverride() ?? profile.headline;
    this.seo.setPage({
      title: SITE_NAME,
      description: `${headline}。${profile.summary}`,
      path: this.path,
      noIndex: !!this.jobSlug,
      structuredData: (person) => ({
        '@context': 'https://schema.org',
        '@type': 'ProfilePage',
        url: this.seo.urlOf(this.path),
        mainEntity: {
          ...person,
          description: profile.summary,
          // 沒有內容的項目不輸出
          knowsAbout: skills.length ? skills.map((s) => s.name) : undefined,
          sameAs: links.length ? links : undefined,
        },
      }),
    });
  }
}
