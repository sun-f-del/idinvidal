import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CvDownload, fileNameOf } from './cv-download';

describe('CvDownload', () => {
  async function setup() {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    const fixture = TestBed.createComponent(CvDownload);
    await fixture.whenStable();
    const link = (fixture.nativeElement as HTMLElement).querySelector('a')!;
    return { fixture, link, http: TestBed.inject(HttpTestingController) };
  }

  it('shows progress, ignores repeated clicks and allows retry after a failure', async () => {
    const { fixture, link, http } = await setup();
    link.click();
    link.click();
    await fixture.whenStable();
    expect(link.textContent).toContain('產生中…');
    expect(link.querySelector('.spinner')).not.toBeNull();

    // 重複點擊只送出一次，否則 expectOne 會失敗
    http.expectOne('/api/cv.pdf').flush(new Blob(), { status: 500, statusText: 'Error' });
    await fixture.whenStable();
    expect(link.textContent).toContain('下載 PDF 履歷');
    expect(fixture.nativeElement.textContent).toContain('下載失敗');

    link.click();
    await fixture.whenStable();
    expect(fixture.nativeElement.textContent).not.toContain('下載失敗');
    http.expectOne('/api/cv.pdf');
  });

  it('reads the Chinese file name', () => {
    expect(fileNameOf("attachment; filename=\"__.pdf\"; filename*=UTF-8''%E5%B1%A5%E6%AD%B7.pdf")).toBe('履歷.pdf');
    expect(fileNameOf(null)).toBeNull();
  });
});
