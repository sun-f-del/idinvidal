import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Experience, ProjectSummary } from '../../core/models';
import { PeriodPipe } from '../period.pipe';

interface Bar {
  label: string;
  startDate: string;
  endDate: string | null;
  /** 有專案頁可連結時才有值 */
  slug: string | null;
  left: number;
  width: number;
  duration: string;
}

interface Tick {
  year: number;
  left: number;
}

/** 經歷年代圖：以共同的時間軸顯示工作經歷與專案的起訖。 */
@Component({
  selector: 'app-timeline',
  imports: [PeriodPipe, RouterLink],
  templateUrl: './timeline.html',
  styleUrl: './timeline.scss',
})
export class Timeline {
  readonly experiences = input.required<Experience[]>();
  readonly projects = input.required<ProjectSummary[]>();

  /** 超過此位置的年份文字在手機上會超出右緣，只畫格線。 */
  protected readonly maxLabelLeft = 88;

  private readonly now = currentMonth();

  private readonly range = computed(() => {
    const items = [...this.experiences(), ...this.projects()];
    const start = Math.min(...items.map((x) => toMonths(x.startDate)));
    const end = Math.max(...items.map((x) => (x.endDate ? toMonths(x.endDate) + 1 : this.now)));
    // 從整年開始，刻度才會對齊年份
    const first = Math.floor(start / 12) * 12;
    return { first, length: Math.max(end - first, 12) };
  });

  protected readonly groups = computed(() =>
    [
      {
        name: '工作經歷',
        kind: 'experience',
        bars: this.experiences().map((x) => this.toBar(x, x.companyName, null)),
      },
      {
        name: '專案',
        kind: 'project',
        bars: this.projects().map((x) => this.toBar(x, x.title, x.slug)),
      },
    ].filter((group) => group.bars.length > 0),
  );

  protected readonly ticks = computed<Tick[]>(() => {
    const { first, length } = this.range();
    const years = length / 12;
    // 年份過多時加大間隔，避免文字重疊
    const step = years <= 6 ? 1 : years <= 14 ? 2 : 5;
    const ticks: Tick[] = [];
    for (let i = 0; i * step * 12 < length; i++) {
      ticks.push({ year: first / 12 + i * step, left: ((i * step * 12) / length) * 100 });
    }
    return ticks;
  });

  private toBar(
    item: { startDate: string; endDate: string | null },
    label: string,
    slug: string | null,
  ): Bar {
    const { first, length } = this.range();
    const start = toMonths(item.startDate);
    // 結束月份算到月底；未來才開始的項目至少顯示一個月
    const end = Math.max(item.endDate ? toMonths(item.endDate) + 1 : this.now, start + 1);
    return {
      label,
      startDate: item.startDate,
      endDate: item.endDate,
      slug,
      left: ((start - first) / length) * 100,
      width: ((end - start) / length) * 100,
      duration: formatDuration(end - start),
    };
  }
}

/** 將 yyyy-MM-dd 換算為從西元 0 年起的月數。 */
function toMonths(date: string): number {
  const [year, month] = date.split('-').map(Number);
  return year * 12 + month - 1;
}

function currentMonth(): number {
  const now = new Date();
  return now.getFullYear() * 12 + now.getMonth() + 1;
}

function formatDuration(months: number): string {
  const years = Math.floor(months / 12);
  const rest = months % 12;
  return [years ? `${years} 年` : '', rest ? `${rest} 個月` : ''].filter(Boolean).join(' ');
}
