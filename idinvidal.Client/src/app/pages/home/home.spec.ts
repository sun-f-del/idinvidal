import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { ProjectSummary, SkillCategory } from '../../core/models';
import { Home } from './home';

describe('Home', () => {
  const project = (slug: string, isFeatured: boolean, thumbnailUrl: string | null = null): ProjectSummary => ({
    slug, title: slug, role: '後端', summary: '摘要', startDate: '2024-01-01', endDate: null, isFeatured, thumbnailUrl, skills: [],
  });
  const skills: SkillCategory[] = [
    {
      name: '後端',
      skills: [
        { name: 'C#', level: 'Expert', startedYear: null, evidence: [{ projectSlug: 'a', projectTitle: 'a', note: null }] },
        { name: 'Go', level: 'Basic', startedYear: null, evidence: [] },
      ],
    },
  ];

  function setup(jobSlug: string | null = null) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap(jobSlug ? { jobSlug } : {}) } } },
      ],
    });
    const fixture = TestBed.createComponent(Home);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/profile').flush({
      fullName: '王小明', headline: '工程師', summary: '簡介', story: null, keywords: null,
      location: null, gitHubUrl: null, linkedInUrl: null, highlights: [],
    });
    return { fixture, http, element: fixture.nativeElement as HTMLElement };
  }

  it('shows featured projects and only skills backed by a project', async () => {
    const { fixture, http, element } = setup();
    http.expectOne('/api/projects').flush([project('plain', true), project('chosen', true, '/api/documents/5'), project('second', true, '/api/documents/6'), project('other', false, '/api/documents/7')]);
    http.expectOne('/api/skills').flush(skills);
    await fixture.whenStable();

    expect(element.querySelector('a[href="/projects/chosen"]')).not.toBeNull();
    expect(element.querySelector('a[href="/projects/other"]')).toBeNull();
    const hero = element.querySelector('.proof');
    expect(hero?.getAttribute('href')).toBe('/projects/chosen');
    expect(hero?.textContent).toContain('代表專案：chosen');
    // 頁首已有的圖片，精選專案不重複
    const images = (selector: string) =>
      Array.from(element.querySelectorAll(`${selector} img`), (x) => x.getAttribute('src'));
    expect(images('.proof')).toEqual(['/api/documents/5']);
    expect(images('.cards')).toEqual(['/api/documents/6']);
    const titles = Array.from(element.querySelectorAll('.card h3'), (x) => x.textContent);
    expect(titles).toEqual(['chosen', 'plain', 'second']);
    const tags = Array.from(element.querySelectorAll('.tags a'));
    expect(tags.map((a) => a.getAttribute('href'))).toEqual(['/projects?skill=C%23']);
    expect(tags[0].textContent).toContain('1 個專案');
  });

  it('shows only text at the top when no featured project has a screenshot', async () => {
    const { fixture, http, element } = setup();
    http.expectOne('/api/projects').flush([project('plain', true), project('other', false, '/api/documents/7')]);
    http.expectOne('/api/skills').flush(skills);
    await fixture.whenStable();

    expect(element.querySelector('.proof')).toBeNull();
    expect(element.querySelector('.hero')?.classList).not.toContain('split');
    expect(element.querySelector('.card a')?.getAttribute('href')).toBe('/projects/plain');
  });

  it('overrides the headline and featured project order when visited through a job link', async () => {
    const { fixture, http, element } = setup('backend-a');
    http.expectOne('/api/projects').flush([project('plain', true, '/api/documents/1'), project('chosen', false, '/api/documents/5')]);
    http.expectOne('/api/skills').flush(skills);
    http.expectOne('/api/job-links/backend-a').flush({ headline: '後端工程師', featuredProjectSlugs: ['chosen'] });
    await fixture.whenStable();

    expect(element.querySelector('h1')?.textContent).toContain('後端工程師');
    const titles = Array.from(element.querySelectorAll('.card h3'), (x) => x.textContent);
    expect(titles).toEqual(['chosen']);
  });

  it('keeps the profile when other content fails to load', async () => {
    const { fixture, http, element } = setup();
    http.expectOne('/api/projects').flush(null, { status: 500, statusText: 'Error' });
    http.expectOne('/api/skills').flush(skills);
    await fixture.whenStable();

    expect(element.querySelector('h1')?.textContent).toContain('王小明');
    expect(element.textContent).toContain('資料載入失敗');
    expect(element.querySelectorAll('.tags a').length).toBe(1);
  });
});
