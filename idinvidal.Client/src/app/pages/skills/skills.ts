import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { SkillLevel } from '../../core/models';
import { SeoService } from '../../core/seo.service';
import { LoadMessage } from '../../shared/load-message';

@Component({
  selector: 'app-skills',
  imports: [LoadMessage, RouterLink],
  templateUrl: './skills.html',
  styleUrl: './skills.scss',
})
export class Skills {
  private readonly content = inject(ContentService);
  protected readonly state = loadContent({
    key: 'skills',
    request: () => this.content.getSkills(),
  });

  protected readonly levels: Record<SkillLevel, string> = {
    Basic: '了解',
    Proficient: '熟悉',
    Expert: '精通',
  };

  constructor() {
    inject(SeoService).setPage({
      title: '技能',
      description: '各項技能的熟悉程度，以及實際使用這些技能的專案。',
      path: '/skills',
    });
  }
}
