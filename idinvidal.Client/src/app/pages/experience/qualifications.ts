import { Component, input } from '@angular/core';
import { LoadState } from '../../core/load-content';
import { Qualifications as Data } from '../../core/models';
import { LoadMessage } from '../../shared/load-message';
import { MonthPipe, PeriodPipe } from '../../shared/period.pipe';

/** 經歷頁下方的學歷、證照與語言能力，沒有資料的項目不顯示。 */
@Component({
  selector: 'app-qualifications',
  imports: [LoadMessage, MonthPipe, PeriodPipe],
  templateUrl: './qualifications.html',
})
export class Qualifications {
  readonly state = input.required<LoadState<Data>>();

  // 只比較到日期，用字串比較即可（ISO 8601 的日期字串，字母順序就是時間順序）
  private readonly today = new Date().toISOString().slice(0, 10);

  protected isExpired(expiryDate: string | null): boolean {
    return !!expiryDate && expiryDate < this.today;
  }
}
