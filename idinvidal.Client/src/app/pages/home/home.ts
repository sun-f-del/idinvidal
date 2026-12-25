import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { Highlight, HighlightType, Profile, ProjectSummary, SkillCategory } from '../../core/models';
import { SeoService } from '../../core/seo.service';
import { SITE_NAME } from '../../core/site';
import { CvDownload } from '../../shared/cv-download';
import { LoadMessage } from '../../shared/load-message';
import { skillAnchor } from '../../shared/skill-anchor';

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

  protected readonly anchor = skillAnchor;
  protected readonly state;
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
    this.state = loadContent({
      key: 'profile',
      request: () => this.content.getProfile(),
      onReady: (profile) => this.describe(profile),
    });
  }

  protected ofType(highlights: Highlight[], type: HighlightType): Highlight[] {
    return highlights.filter((h) => h.type === type);
  }

  protected featuredOf(projects: ProjectSummary[]): ProjectSummary[] {
    return projects.filter((p) => p.isFeatured);
  }

  /** 只列出有專案佐證的技能，其餘在技能頁。 */
  protected withEvidence(categories: SkillCategory[]) {
    return categories.flatMap((c) => c.skills).filter((s) => s.evidence.length);
  }

  private describe(profile: Profile): void {
    this.seo.setPage({
      title: `${profile.fullName} － ${profile.headline}`,
      description: `${profile.headline}。${profile.summary}`,
      path: '/',
      structuredData: {
        '@context': 'https://schema.org',
        '@type': 'ProfilePage',
        mainEntity: {
          '@type': 'Person',
          name: profile.fullName,
          description: profile.headline,
          sameAs: [profile.gitHubUrl, profile.linkedInUrl].filter(Boolean),
        },
      },
    });
  }
}
