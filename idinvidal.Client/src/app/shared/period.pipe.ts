import { Pipe, PipeTransform } from '@angular/core';

/** 將日期顯示為「2020/01」。 */
@Pipe({ name: 'month' })
export class MonthPipe implements PipeTransform {
  transform(date: string): string {
    return formatMonth(date);
  }
}

/** 將起訖日期顯示為「2020/01 – 2022/03」，沒有結束日時顯示「至今」。 */
@Pipe({ name: 'period' })
export class PeriodPipe implements PipeTransform {
  transform(value: { startDate: string; endDate: string | null }, ongoing = '至今'): string {
    return `${formatMonth(value.startDate)} – ${value.endDate ? formatMonth(value.endDate) : ongoing}`;
  }
}

// 直接處理字串，避免 Date 的時區換算造成日期偏移
function formatMonth(date: string): string {
  return date.slice(0, 7).replace('-', '/');
}
