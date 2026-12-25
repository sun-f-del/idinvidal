import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ContentService } from '../../core/content.service';
import { loadInBrowser } from '../../core/load-state';
import { LoadMessage } from '../../shared/load-message';
import { PeriodPipe } from '../../shared/period.pipe';

@Component({
  selector: 'app-projects',
  imports: [LoadMessage, PeriodPipe, RouterLink],
  template: `
    <h1>專案</h1>
    @let s = state();
    @if (s.status === 'ready') {
      @for (project of s.data; track project.slug) {
        <article class="card">
          <h2>
            <a [routerLink]="['/projects', project.slug]">{{ project.title }}</a>
            @if (project.isFeatured) {
              <span class="tag">精選</span>
            }
          </h2>
          <p class="muted">{{ project.role }}｜{{ project | period }}</p>
          <p class="text">{{ project.summary }}</p>
          <ul class="inline">
            @for (skill of project.skills; track skill) {
              <li class="tag">{{ skill }}</li>
            }
          </ul>
        </article>
      } @empty {
        <p>內容準備中。</p>
      }
    } @else {
      <app-load-message [status]="s.status" />
    }
  `,
})
export class Projects {
  private readonly content = inject(ContentService);
  protected readonly state = loadInBrowser(() => this.content.getProjects());
}
