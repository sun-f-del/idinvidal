import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { ProjectDetail } from '../../core/models';
import { ProjectDetailPage } from './project-detail';

describe('ProjectDetailPage', () => {
  // jsdom 沒有 ResizeObserver
  beforeEach(() => {
    vi.stubGlobal('ResizeObserver', class { observe() {} disconnect() {} });
  });
  afterEach(() => vi.unstubAllGlobals());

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
      skills: [{ name: 'SQL Server', note: null }],
      improvements: [
        { title: '查詢變快', recordedDate: '2024-05-01', problem: '慢', cause: '缺索引', action: '加索引', verification: '量測三次' },
      ],
      documents: [
        { title: '預約', kind: 'Diagram', url: '/api/documents/1', isImage: true, sizeBytes: 10 },
        { title: '規格', kind: 'Requirement', url: '/api/documents/2', isImage: false, sizeBytes: 2048 },
      ],
    };
    request.flush(project);
    await fixture.whenStable();

    expect(element.querySelector('h1')?.textContent).toBe('示範專案');
    expect(element.textContent).toContain('2024/01 – 至今');
    expect(element.textContent).toContain('量測三次');
    expect(element.querySelector('img')?.alt).toBe('預約（流程圖）');
    expect(element.querySelectorAll('app-image-viewer').length).toBe(1);
    expect(element.textContent).toContain('PDF，2 KB');
    expect(element.querySelector('a[href="/skills#SQL-Server"]')?.textContent).toBe('SQL Server');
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
