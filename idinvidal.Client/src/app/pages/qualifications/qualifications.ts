import { Component, inject } from '@angular/core';
import { ContentService } from '../../core/content.service';
import { loadInBrowser } from '../../core/load-state';
import { LoadMessage } from '../../shared/load-message';
import { MonthPipe, PeriodPipe } from '../../shared/period.pipe';

@Component({
  selector: 'app-qualifications',
  imports: [LoadMessage, MonthPipe, PeriodPipe],
  template: `
    <h1>學歷與證照</h1>
    @let s = state();
    @if (s.status === 'ready') {
      @let data = s.data;
      @if (data.educations.length) {
        <section>
          <h2>學歷</h2>
          @for (item of data.educations; track $index) {
            <article class="card">
              <h3>{{ item.school }}</h3>
              <p>{{ item.major }} {{ item.degree }}</p>
              <p class="muted">{{ item | period: '在學' }}</p>
            </article>
          }
        </section>
      }
      @if (data.certifications.length) {
        <section>
          <h2>證照</h2>
          @for (item of data.certifications; track $index) {
            <article class="card">
              <h3>{{ item.name }}</h3>
              <p>{{ item.issuer }}</p>
              <p class="muted">
                {{ item.issuedDate | month }} 取得{{
                  item.expiryDate ? '，有效至 ' + (item.expiryDate | month) : ''
                }}
              </p>
              @if (item.credentialUrl; as url) {
                <p><a [href]="url" target="_blank" rel="noopener">查證連結</a></p>
              }
            </article>
          }
        </section>
      }
      @if (data.languages.length) {
        <section>
          <h2>語言能力</h2>
          <ul>
            @for (item of data.languages; track item.name) {
              <li>{{ item.name }}：{{ item.level }}</li>
            }
          </ul>
        </section>
      }
      @if (!data.educations.length && !data.certifications.length && !data.languages.length) {
        <p>內容準備中。</p>
      }
    } @else {
      <app-load-message [status]="s.status" />
    }
  `,
})
export class Qualifications {
  private readonly content = inject(ContentService);
  protected readonly state = loadInBrowser(() => this.content.getQualifications());
}
