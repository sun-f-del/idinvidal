import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ContentService } from '../../core/content.service';
import { loadInBrowser } from '../../core/load-state';
import { LoadMessage } from '../../shared/load-message';
import { PeriodPipe } from '../../shared/period.pipe';

@Component({
  selector: 'app-experience',
  imports: [LoadMessage, PeriodPipe, RouterLink],
  template: `
    <h1>工作經歷</h1>
    @let s = state();
    @if (s.status === 'ready') {
      @for (item of s.data; track item.id) {
        <article class="card">
          <h2>{{ item.companyName }}｜{{ item.jobTitle }}</h2>
          <p class="muted">{{ item | period }}</p>
          <p class="text">{{ item.summary }}</p>
          @if (item.achievements.length) {
            <ul>
              @for (achievement of item.achievements; track $index) {
                <li>{{ achievement }}</li>
              }
            </ul>
          }
          @if (item.projects.length) {
            <p>
              相關專案：
              @for (project of item.projects; track project.slug) {
                <a [routerLink]="['/projects', project.slug]">{{ project.title }}</a
                >{{ $last ? '' : '、' }}
              }
            </p>
          }
        </article>
      } @empty {
        <p>內容準備中。</p>
      }
    } @else {
      <app-load-message [status]="s.status" />
    }
  `,
})
export class Experience {
  private readonly content = inject(ContentService);
  protected readonly state = loadInBrowser(() => this.content.getExperiences());
}
