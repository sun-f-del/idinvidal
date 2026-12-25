import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Experience, ProjectSummary } from '../../core/models';
import { Timeline } from './timeline';

describe('Timeline', () => {
  const experience = (startDate: string, endDate: string | null) =>
    ({ id: 1, companyName: '公司', startDate, endDate }) as Experience;
  const project = (startDate: string, endDate: string | null) =>
    ({ slug: 'demo', title: '專案', startDate, endDate }) as ProjectSummary;

  async function render(experiences: Experience[], projects: ProjectSummary[]) {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(Timeline);
    fixture.componentRef.setInput('experiences', experiences);
    fixture.componentRef.setInput('projects', projects);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('positions bars on a shared year axis', async () => {
    const element = await render(
      [experience('2020-07-01', '2021-12-31')],
      [project('2020-01-01', '2020-12-31')],
    );
    const [work, side] = element.querySelectorAll<HTMLElement>('.bar');

    // 範圍為 2020/01 到 2021/12，共 24 個月
    expect(parseFloat(work.style.left)).toBeCloseTo(25);
    expect(parseFloat(work.style.width)).toBeCloseTo(75);
    expect(parseFloat(side.style.left)).toBeCloseTo(0);
    expect(parseFloat(side.style.width)).toBeCloseTo(50);
    expect(element.textContent).toContain('1 年 6 個月');
    expect(Array.from(element.querySelectorAll('.tick'), (t) => t.textContent)).toEqual(['2020', '2021']);
  });

  it('extends ongoing items to the end of the axis', async () => {
    const element = await render([experience('2020-01-01', null)], []);
    const bar = element.querySelector<HTMLElement>('.bar')!;
    expect(parseFloat(bar.style.left) + parseFloat(bar.style.width)).toBeCloseTo(100);
    expect(element.textContent).toContain('至今');
  });
});
