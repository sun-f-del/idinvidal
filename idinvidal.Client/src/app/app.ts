import { Component, computed, HostBinding, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ContentService } from './core/content.service';
import { loadContent } from './core/load-content';
import { Profile } from './core/models';
import { SeoService } from './core/seo.service';
import { SITE_NAME } from './core/site';
import { CvDownload } from './shared/cv-download';
import { ScrollReveal } from './shared/scroll-reveal';
import { TextSize } from './shared/text-size';

@Component({
  selector: 'app-root',
  imports: [CvDownload, RouterLink, RouterLinkActive, RouterOutlet, TextSize],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  protected readonly menuOpen = signal(false);
  protected readonly year = new Date().getFullYear();

  // Kelly 範本的手機選單靠祖先元素上的 .mobile-nav-active 類別切換顯示（見 vendor/kelly/main.css）
  @HostBinding('class.mobile-nav-active')
  protected get mobileNavActive(): boolean {
    return this.menuOpen();
  }

  private readonly profile = signal<Profile | null>(null);
  protected readonly profileLinks = computed(() => this.profile() ?? { gitHubUrl: null, linkedInUrl: null });
  // 載入前顯示站名，載入後改顯示本人姓名，Logo 跟頁尾才能真正代表本人
  protected readonly siteName = computed(() => this.profile()?.fullName ?? SITE_NAME);

  constructor() {
    inject(ScrollReveal);
    const content = inject(ContentService);
    const seo = inject(SeoService);
    // 每一頁的標題都包含姓名與職稱。載入失敗時只顯示頁名
    loadContent({
      key: 'profile',
      request: () => content.getProfile(),
      onReady: (profile) => {
        seo.setOwner(profile);
        this.profile.set(profile);
      },
    });
  }

  protected closeMenu(toggle: HTMLElement): void {
    if (this.menuOpen()) {
      this.menuOpen.set(false);
      toggle.focus();
    }
  }

  /** 頁面設有 base href，直接使用錨點會跳回首頁，因此改以程式移動焦點。 */
  protected focusMain(event: Event, main: HTMLElement): void {
    event.preventDefault();
    main.focus();
  }
}
