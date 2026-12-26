import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SkillCategory } from '../../core/models';
import { Skills } from './skills';

describe('Skills', () => {
  // jsdom 沒有 ResizeObserver
  beforeEach(() => {
    vi.stubGlobal('ResizeObserver', class { observe() {} disconnect() {} });
  });
  afterEach(() => vi.unstubAllGlobals());

  it('shows where each skill was used instead of a self-rated level', async () => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    const fixture = TestBed.createComponent(Skills);
    fixture.detectChanges();
    const evidence = ['a', 'b'].map((x) => ({ projectSlug: x, projectTitle: `專案 ${x}`, note: x === 'a' ? '查詢調校' : null }));
    const categories: SkillCategory[] = [
      {
        name: '後端',
        skills: [
          { name: 'C#', level: 'Expert', startedYear: 2019, evidence },
          { name: 'Go', level: 'Basic', startedYear: null, evidence: evidence.slice(0, 1) },
          { name: 'Redis', level: 'Proficient', startedYear: 2022, evidence: [] },
          { name: 'Rust', level: 'Basic', startedYear: null, evidence: [] },
        ],
      },
    ];
    TestBed.inject(HttpTestingController).expectOne('/api/skills').flush(categories);
    await fixture.whenStable();

    const element = fixture.nativeElement as HTMLElement;
    const usage = Array.from(element.querySelectorAll('.wall li'), (x) => x.querySelector('.muted')?.textContent);
    expect(usage).toEqual(['用在 2 個專案，2019 年開始使用', '用在 1 個專案', '2022 年開始使用', undefined]);
    expect(element.textContent).not.toMatch(/精通|熟悉|了解/);
    expect(element.querySelector('a[href="/projects/a"]')?.parentElement?.textContent).toContain('專案 a：查詢調校');
  });
});
