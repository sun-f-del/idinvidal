import { Component, inject, input } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { tap } from 'rxjs';
import { ContentService } from '../../core/content.service';
import { loadInBrowser } from '../../core/load-state';
import { LoadMessage } from '../../shared/load-message';
import { PeriodPipe } from '../../shared/period.pipe';

@Component({
  selector: 'app-project-detail',
  imports: [LoadMessage, PeriodPipe, RouterLink],
  templateUrl: './project-detail.html',
})
export class ProjectDetailPage {
  /** 由路由參數帶入 */
  readonly slug = input.required<string>();

  private readonly content = inject(ContentService);
  private readonly title = inject(Title);
  protected readonly state = loadInBrowser(() =>
    this.content.getProject(this.slug()).pipe(tap((project) => this.title.setTitle(project.title))),
  );
}
