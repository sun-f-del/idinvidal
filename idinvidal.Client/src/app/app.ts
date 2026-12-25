import { Component, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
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
