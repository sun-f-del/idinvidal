import { Component, inject } from '@angular/core';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { SeoService } from '../../core/seo.service';
import { LoadMessage } from '../../shared/load-message';
import { MonthPipe, PeriodPipe } from '../../shared/period.pipe';

@Component({
  selector: 'app-qualifications',
  imports: [LoadMessage, MonthPipe, PeriodPipe],
  templateUrl: './qualifications.html',
})
export class Qualifications {
  private readonly content = inject(ContentService);
  protected readonly state = loadContent({
    key: 'qualifications',
    request: () => this.content.getQualifications(),
  });

  constructor() {
    inject(SeoService).setPage({
      title: '學歷與證照',
      description: '學歷、專業證照與語言能力。',
      path: '/qualifications',
    });
  }
}
