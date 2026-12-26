import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ContentService } from './core/content.service';
import { loadContent } from './core/load-content';
import { SeoService } from './core/seo.service';
import { CvDownload } from './shared/cv-download';
import { TextSize } from './shared/text-size';

@Component({
  selector: 'app-root',
  imports: [CvDownload, RouterLink, RouterLinkActive, RouterOutlet, TextSize],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  protected readonly menuOpen = signal(false);

  constructor() {
    const content = inject(ContentService);
    const seo = inject(SeoService);
    // 每一頁的標題都包含姓名與職稱。載入失敗時只顯示頁名
    loadContent({
      key: 'profile',
      request: () => content.getProfile(),
      onReady: (profile) => seo.setOwner(profile),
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
