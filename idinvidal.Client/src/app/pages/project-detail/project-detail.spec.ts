import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { ProjectDetail } from '../../core/models';
import { ProjectDetailPage } from './project-detail';

describe('ProjectDetailPage', () => {
  async function setup() {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ slug: 'demo' }) } },
        },
      ],
    });
    const fixture = TestBed.createComponent(ProjectDetailPage);
    fixture.detectChanges();
    const request = TestBed.inject(HttpTestingController).expectOne('/api/projects/demo');
    return { fixture, request, element: fixture.nativeElement as HTMLElement };
  }

  it('shows the project', async () => {
    const { fixture, request, element } = await setup();
    const project: ProjectDetail = {
      slug: 'demo', title: '示範專案', role: '後端', summary: '摘要', problem: '問題', solution: '做法',
      result: '成果', startDate: '2024-01-01', endDate: null, repoUrl: null, demoUrl: null,
      skills: [{ name: 'C#', note: null }],
    };
    request.flush(project);
    await fixture.whenStable();

    expect(element.querySelector('h1')?.textContent).toBe('示範專案');
    expect(element.textContent).toContain('2024/01 – 至今');
    expect(document.title).toContain('示範專案');
    expect(document.head.querySelector('meta[name="robots"]')).toBeNull();
  });

  it('shows a message when the project does not exist', async () => {
    const { fixture, request, element } = await setup();
    request.flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    expect(element.textContent).toContain('找不到這個專案');
    expect(document.head.querySelector('meta[name="robots"]')?.getAttribute('content')).toBe('noindex');
  });
});
