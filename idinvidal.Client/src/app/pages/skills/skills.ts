import { ViewportScroller } from '@angular/common';
import { Component, ElementRef, Injector, afterNextRender, inject, signal, viewChild } from '@angular/core';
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

  /** 點選後在對話框顯示完整內容的技能，沒有真實圖片時以此產生代表色與縮寫。 */
  protected readonly selected = signal<Skill | null>(null);
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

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

  protected open(skill: Skill): void {
    this.selected.set(skill);
    this.dialog().nativeElement.showModal();
  }

  /** 沒有現成圖示時，用名稱縮寫代表這項技能。 */
  protected initials(name: string): string {
    const firstWord = name.trim().split(/[\s（(]/)[0] || name;
    if (firstWord.length <= 4) {
      return firstWord;
    }
    const letters = firstWord.match(/[A-Za-z0-9]/g);
    return (letters ? letters.slice(0, 2).join('') : firstWord.slice(0, 2)).toUpperCase();
  }

  /** 由名稱推算固定顏色，同一項技能每次顯示都一樣。 */
  protected color(name: string): string {
    let hash = 0;
    for (let i = 0; i < name.length; i++) {
      hash = (hash * 31 + name.charCodeAt(i)) >>> 0;
    }
    return `hsl(${hash % 360}, 60%, 40%)`;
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
