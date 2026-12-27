import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ProjectSummary } from '../../core/models';
import { Projects } from './projects';

describe('Projects', () => {
  const project = (slug: string, ...skills: string[]): ProjectSummary => ({
    slug, title: slug, role: '後端', summary: '摘要', startDate: '2024-01-01', endDate: null, isFeatured: false, thumbnailUrl: null, skills,
  });

  async function open(url: string, projects: ProjectSummary[]) {
    TestBed.configureTestingModule({
      providers: [provideRouter([{ path: 'projects', component: Projects }]), provideHttpClient(), provideHttpClientTesting()],
    });
    const harness = await RouterTestingHarness.create(url);
    TestBed.inject(HttpTestingController).expectOne('/api/projects').flush(projects);
    await harness.fixture.whenStable();
    const element = harness.routeNativeElement!;
    const shown = () => Array.from(element.querySelectorAll('article:not([hidden]) h2'), (x) => x.textContent!.trim());
    return { harness, element, shown };
  }

  it('filters by skill and keeps the choice in the address', async () => {
    const { harness, element, shown } = await open('/projects', [project('a', 'C#'), project('b', 'Go'), project('c', 'C#'), project('d')]);
    expect(shown()).toEqual(['a', 'b', 'c', 'd']);

    const buttons = () => Array.from(element.querySelectorAll<HTMLButtonElement>('.portfolio-filters button'));
    expect(buttons().map((x) => x.textContent?.trim())).toEqual(['全部', 'C#（2）', 'Go（1）']);
    buttons()[1].click();
    await harness.fixture.whenStable();

    expect(shown()).toEqual(['a', 'c']);
    expect(element.querySelector('[role="status"]')?.textContent).toContain('2');
    expect(TestBed.inject(Router).url).toBe('/projects?skill=C%23');
  });

  it('loads only the first visible thumbnail early', async () => {
    const withImage = (slug: string, skill: string) => ({ ...project(slug, skill), thumbnailUrl: `/${slug}.png` });
    const { harness, element } = await open('/projects', [project('a', 'C#'), withImage('b', 'C#'), withImage('c', 'Go')]);
    const loading = () => Array.from(element.querySelectorAll('img'), (x) => x.getAttribute('loading'));
    expect(loading()).toEqual(['eager', 'lazy']);

    await harness.navigateByUrl('/projects?skill=Go');
    expect(loading()).toEqual(['lazy', 'eager']);
  });

  it('applies the skill in the address, and shows everything when it is unknown', async () => {
    const { harness, element, shown } = await open('/projects?skill=Go', [project('a', 'C#'), project('b', 'Go')]);
    expect(shown()).toEqual(['b']);
    const active = () => element.querySelector('.portfolio-filters button.filter-active')?.textContent?.trim();
    expect(active()).toBe('Go（1）');

    await harness.navigateByUrl('/projects?skill=Unknown');
    expect(shown()).toEqual(['a', 'b']);
    expect(element.querySelector('.portfolio-filters')).toBeNull();
  });

  it('shows a message instead of crashing when there are no projects yet', async () => {
    const { element } = await open('/projects', []);
    expect(element.textContent).toContain('內容準備中');
  });
});
