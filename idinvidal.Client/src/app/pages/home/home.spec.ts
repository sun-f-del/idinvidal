import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ProjectSummary, SkillCategory } from '../../core/models';
import { Home } from './home';

describe('Home', () => {
  const project = (slug: string, isFeatured: boolean): ProjectSummary => ({
    slug, title: slug, role: '後端', summary: '摘要', startDate: '2024-01-01', endDate: null, isFeatured, skills: [],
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

  function setup() {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    const fixture = TestBed.createComponent(Home);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/profile').flush({
      fullName: '王小明', headline: '工程師', summary: '簡介', location: null, gitHubUrl: null, linkedInUrl: null, highlights: [],
    });
    return { fixture, http, element: fixture.nativeElement as HTMLElement };
  }

  it('shows featured projects and only skills backed by a project', async () => {
    const { fixture, http, element } = setup();
    http.expectOne('/api/projects').flush([project('chosen', true), project('other', false)]);
    http.expectOne('/api/skills').flush(skills);
    await fixture.whenStable();

    expect(element.querySelector('a[href="/projects/chosen"]')).not.toBeNull();
    expect(element.querySelector('a[href="/projects/other"]')).toBeNull();
    const tags = Array.from(element.querySelectorAll('.tags a'));
    expect(tags.map((a) => a.getAttribute('href'))).toEqual(['/skills#C#']);
    expect(tags[0].textContent).toContain('1 個專案');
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
