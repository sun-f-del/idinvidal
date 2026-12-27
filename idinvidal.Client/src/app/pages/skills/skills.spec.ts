import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SkillCategory } from '../../core/models';
import { Skills } from './skills';

describe('Skills', () => {
  // jsdom 沒有 ResizeObserver 與 dialog
  beforeEach(() => {
    vi.stubGlobal('ResizeObserver', class { observe() {} disconnect() {} });
    HTMLDialogElement.prototype.showModal = function () { this.open = true; };
  });
  afterEach(() => vi.unstubAllGlobals());

  it('shows each skill as a chip, with usage and evidence revealed after clicking it', async () => {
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
    const chips = Array.from(element.querySelectorAll<HTMLButtonElement>('.wall .chip'));
    expect(chips.map((x) => x.querySelector('.label')?.textContent)).toEqual(['C#', 'Go', 'Redis', 'Rust']);
    // 卡片本身不先顯示用量或證明連結，點開才看得到
    expect(element.querySelector('.wall .muted')).toBeNull();
    expect(element.textContent).not.toMatch(/精通|熟悉|了解/);

    chips[0].click();
    await fixture.whenStable();
    const dialog = element.querySelector('dialog')!;
    expect((dialog as HTMLDialogElement).open).toBe(true);
    expect(dialog.querySelector('h3')?.textContent).toBe('C#');
    expect(dialog.querySelector('.muted')?.textContent).toBe('用在 2 個專案，2019 年開始使用');
    expect(dialog.querySelector('a[href="/projects/a"]')?.parentElement?.textContent).toContain('專案 a：查詢調校');

    chips[1].click();
    await fixture.whenStable();
    expect(dialog.querySelector('h3')?.textContent).toBe('Go');
    expect(dialog.querySelector('.muted')?.textContent).toBe('用在 1 個專案');

    chips[2].click();
    await fixture.whenStable();
    expect(dialog.querySelector('.muted')?.textContent).toBe('2022 年開始使用');

    chips[3].click();
    await fixture.whenStable();
    expect(dialog.querySelector('.muted')).toBeNull();
  });
});
