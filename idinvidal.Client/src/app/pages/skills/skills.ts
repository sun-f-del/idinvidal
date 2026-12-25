import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ContentService } from '../../core/content.service';
import { loadInBrowser } from '../../core/load-state';
import { SkillLevel } from '../../core/models';
import { LoadMessage } from '../../shared/load-message';

@Component({
  selector: 'app-skills',
  imports: [LoadMessage, RouterLink],
  template: `
    <h1>技能</h1>
    @let s = state();
    @if (s.status === 'ready') {
      @for (category of s.data; track category.name) {
        <section>
          <h2>{{ category.name }}</h2>
          @for (skill of category.skills; track skill.name) {
            <article class="card">
              <h3>{{ skill.name }}</h3>
              <p class="muted">
                {{ levels[skill.level] }}
                @if (skill.startedYear) {
                  ，{{ skill.startedYear }} 年開始使用
                }
              </p>
              @if (skill.evidence.length) {
                <ul>
                  @for (evidence of skill.evidence; track evidence.projectSlug) {
                    <li>
                      <a [routerLink]="['/projects', evidence.projectSlug]">{{ evidence.projectTitle }}</a>
                      @if (evidence.note) {
                        ：{{ evidence.note }}
                      }
                    </li>
                  }
                </ul>
              }
            </article>
          }
        </section>
      } @empty {
        <p>內容準備中。</p>
      }
    } @else {
      <app-load-message [status]="s.status" />
    }
  `,
})
export class Skills {
  private readonly content = inject(ContentService);
  protected readonly state = loadInBrowser(() => this.content.getSkills());
  protected readonly levels: Record<SkillLevel, string> = {
    Basic: '了解',
    Proficient: '熟悉',
    Expert: '精通',
  };
}
