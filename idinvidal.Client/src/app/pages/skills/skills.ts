import { ViewportScroller } from '@angular/common';
import { Component, Injector, afterNextRender, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { Skill, SkillCategory } from '../../core/models';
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

  constructor() {
    // 捲動後在標題上方留白，焦點框才不會被切掉
    this.scroller.setOffset([0, 16]);
    inject(SeoService).setPage({
      title: '技能',
      description: '各項技能用在哪些專案，以及從哪一年開始使用。',
      path: '/skills',
    });
  }

  /** 以實際使用紀錄說明，不顯示自評等級。沒有紀錄時為空字串。 */
  protected usage({ evidence, startedYear }: Skill): string {
    return [
      evidence.length ? `用在 ${evidence.length} 個專案` : '',
      startedYear ? `${startedYear} 年開始使用` : '',
    ]
      .filter(Boolean)
      .join('，');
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
