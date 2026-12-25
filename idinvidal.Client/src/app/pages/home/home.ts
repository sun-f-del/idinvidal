import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { Highlight, HighlightType, Profile } from '../../core/models';
import { SeoService } from '../../core/seo.service';
import { SITE_NAME } from '../../core/site';
import { LoadMessage } from '../../shared/load-message';

@Component({
  selector: 'app-home',
  imports: [LoadMessage, RouterLink],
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

  protected readonly state;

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
