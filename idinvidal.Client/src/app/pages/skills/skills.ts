import { ViewportScroller } from '@angular/common';
import { Component, Injector, afterNextRender, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { SkillCategory, SkillLevel } from '../../core/models';
import { SeoService } from '../../core/seo.service';
import { LoadMessage } from '../../shared/load-message';
import { PageNav, PageSection } from '../../shared/page-nav';
import { skillAnchor } from '../../shared/skill-anchor';

@Component({
  selector: 'app-skills',
  imports: [LoadMessage, PageNav, RouterLink],
  templateUrl: './skills.html',
  styleUrl: './skills.scss',
})
export class Skills {
  private readonly content = inject(ContentService);
  private readonly injector = inject(Injector);
  private readonly scroller = inject(ViewportScroller);
  /** 網址指定的技能，捲動一次後清除。 */
  private target = inject(ActivatedRoute).snapshot.fragment;

  protected readonly anchor = skillAnchor;
  protected readonly state = loadContent({
    key: 'skills',
    request: () => this.content.getSkills(),
    onReady: () => this.scrollToTarget(),
  });

  protected readonly levels: Record<SkillLevel, string> = {
    Basic: '了解',
    Proficient: '熟悉',
    Expert: '精通',
  };

  constructor() {
    // 捲動後在標題上方留白，焦點框才不會被切掉
    this.scroller.setOffset([0, 16]);
    inject(SeoService).setPage({
      title: '技能',
      description: '各項技能的熟悉程度，以及實際使用這些技能的專案。',
      path: '/skills',
    });
  }

  /** 加上前綴，避免與同名的技能重複。 */
  protected categoryAnchor(name: string): string {
    return `category-${skillAnchor(name)}`;
  }

  protected sections(categories: SkillCategory[]): PageSection[] {
    return categories.map((x) => ({ id: this.categoryAnchor(x.name), label: x.name }));
  }

  /** 技能在換頁後才載入，路由器捲動時還不存在，因此顯示後再捲動。 */
  private scrollToTarget(): void {
    const target = this.target;
    this.target = null;
    if (target) {
      afterNextRender(() => this.scroller.scrollToAnchor(target), { injector: this.injector });
    }
  }
}
