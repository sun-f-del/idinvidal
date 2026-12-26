import { Component, effect, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { Highlight, HighlightType, Profile, ProjectSummary, Skill, SkillCategory } from '../../core/models';
import { SeoService } from '../../core/seo.service';
import { SITE_NAME } from '../../core/site';
import { CvDownload } from '../../shared/cv-download';
import { srcsetOf } from '../../shared/image-sizes';
import { LoadMessage } from '../../shared/load-message';

@Component({
  selector: 'app-home',
  imports: [CvDownload, LoadMessage, RouterLink],
  templateUrl: './home.html',
  styleUrl: './home.scss',
})
export class Home {
  private readonly content = inject(ContentService);
  private readonly seo = inject(SeoService);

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

  constructor() {
    this.seo.setPage({ title: SITE_NAME, description: '個人履歷：工作經歷、技能與專案。', path: '/' });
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

  /** 精選專案，代表專案排在最前面。 */
  protected featuredOf(projects: ProjectSummary[]): ProjectSummary[] {
    const hero = this.heroOf(projects);
    const others = projects.filter((p) => p.isFeatured && p !== hero);
    return hero ? [hero, ...others] : others;
  }

  /** 頁首的代表專案：第一個有系統畫面的精選專案。都沒有畫面時頁首只顯示文字。 */
  protected heroOf(projects: ProjectSummary[]): ProjectSummary | undefined {
    return projects.find((p) => p.isFeatured && p.thumbnailUrl);
  }

  /** 只列出有專案佐證的技能，其餘在技能頁。 */
  protected withEvidence(categories: SkillCategory[]): Skill[] {
    return categories.flatMap((c) => c.skills).filter((s) => s.evidence.length);
  }

  private describe(profile: Profile, skills: Skill[]): void {
    const links = [profile.gitHubUrl, profile.linkedInUrl].filter(Boolean);
    this.seo.setPage({
      title: SITE_NAME,
      description: `${profile.headline}。${profile.summary}`,
      path: '/',
      structuredData: (person) => ({
        '@context': 'https://schema.org',
        '@type': 'ProfilePage',
        url: this.seo.urlOf('/'),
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
