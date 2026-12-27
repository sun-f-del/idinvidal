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
      result: '成果', reflection: '反思', startDate: '2024-01-01', endDate: null, repoUrl: null, demoUrl: null, videoUrl: 'https://video.example/1',
      skills: [{ name: 'SQL Server', note: null }],
      improvements: [
        { title: '查詢變快', recordedDate: '2024-05-01', problem: '慢', cause: '缺索引', action: '加索引', verification: '量測三次' },
      ],
      documents: [
        { title: '預約', description: null, kind: 'Diagram', url: '/api/documents/1', isImage: true, sizeBytes: 10 },
        { title: '規格', description: '版本二', kind: 'Requirement', url: '/api/documents/2', isImage: false, sizeBytes: 2048 },
        { title: '檢查', description: '擋下客戶名稱', kind: 'Screenshot', url: '/api/documents/3', isImage: true, sizeBytes: 10 },
        { title: '編輯', description: null, kind: 'Screenshot', url: '/api/documents/4', isImage: true, sizeBytes: 10 },
      ],
    };
    request.flush(project);
    await fixture.whenStable();

    expect(element.querySelector('h1')?.textContent).toBe('示範專案');
    expect(Array.from(element.querySelectorAll('.facts dd'), (x) => x.textContent)).toEqual(['後端', '2024/01 – 至今', 'SQL Server']);
    expect(element.querySelector('.result')?.textContent).toContain('成果');
    expect(element.textContent).toContain('量測三次');
    const alts = (selector: string) =>
      Array.from(element.querySelectorAll<HTMLImageElement>(`${selector} figure img`), (x) => x.alt);
    expect(alts('.screens')).toEqual(['檢查', '編輯']);
    // 只有第一張優先載入，其餘捲動到時才載入
    expect(Array.from(element.querySelectorAll('.screens figure img'), (x) => x.getAttribute('loading'))).toEqual(['eager', 'lazy']);
    expect(alts('.details')).toEqual(['預約（流程圖）']);
    expect(element.querySelector('.screens')?.textContent).toContain('擋下客戶名稱');
    expect(element.textContent).toContain('版本二');
    expect(element.querySelector('a[href="https://video.example/1"]')?.textContent).toBe('觀看操作影片');
    expect(element.textContent).toContain('PDF，2 KB');
    expect(element.querySelector('a[href="/skills#SQL-Server"]')?.textContent).toBe('SQL Server');
    expect(element.querySelector('#reflection')).toBeTruthy();
    expect(document.title).toContain('示範專案');
    const jumps = Array.from(element.querySelectorAll('app-page-nav a'), (x) => x.textContent?.trim());
    expect(jumps).toEqual(['成果', '系統畫面', '問題', '做法', '使用技能', '改進紀錄', '反思', '工程文件']);

    // 上一個與下一個依列表順序
    TestBed.inject(HttpTestingController).expectOne('/api/projects').flush([{ slug: 'x', title: '甲' }, { slug: 'demo', title: '示範專案' }, { slug: 'y', title: '乙' }]);
    await fixture.whenStable();
    const near = Array.from(element.querySelectorAll('.neighbors a'), (x) => x.getAttribute('href'));
    expect(near).toEqual(['/projects/x', '/projects/y']);
    // 專案還在準備階段，SeoService 的 ALLOW_CRAWLING 暫時關閉，所有頁面都會標示 noindex；
    // 之後把那個常數改回 true，這裡也要一起改回 toBeNull()。
    expect(document.head.querySelector('meta[name="robots"]')?.getAttribute('content')).toBe('noindex');
  });

  it('shows a message when the project does not exist', async () => {
    const { fixture, request, element } = await setup();
    request.flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    expect(element.textContent).toContain('找不到這個專案');
    expect(document.head.querySelector('meta[name="robots"]')?.getAttribute('content')).toBe('noindex');
  });
});
