import { Component, inject } from '@angular/core';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import { LoadMessage } from '../../shared/load-message';
import { MonthPipe, PeriodPipe } from '../../shared/period.pipe';

/** 經歷頁下方的學歷、證照與語言能力，沒有資料的項目不顯示。 */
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
}
