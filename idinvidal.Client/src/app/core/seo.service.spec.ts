import { TestBed } from '@angular/core/testing';
import { SeoService } from './seo.service';
import { SITE_NAME, SITE_ORIGIN } from './site';

describe('SeoService', () => {
  const contentOf = (selector: string) =>
    Array.from(document.head.querySelectorAll(selector), (x) => x.getAttribute('content'));

  it('uses a full address for the share image and does not repeat it', () => {
    TestBed.configureTestingModule({ providers: [{ provide: SITE_ORIGIN, useValue: 'https://example.com' }] });
    const seo = TestBed.inject(SeoService);
    seo.setPage({ title: '專案', description: '說明', path: '/projects' });
    seo.setPage({ title: '技能', description: '說明', path: '/skills' });

    expect(contentOf('meta[property="og:image"]')).toEqual(['https://example.com/og-image.png']);
    expect(contentOf('meta[name="twitter:card"]')).toEqual(['summary_large_image']);
  });

  it('adds the person to titles and structured data, even when the profile arrives after the page', () => {
    TestBed.configureTestingModule({ providers: [{ provide: SITE_ORIGIN, useValue: 'https://example.com' }] });
    const seo = TestBed.inject(SeoService);
    const data = () => JSON.parse(document.getElementById('structured-data')?.textContent ?? 'null');
    seo.setPage({ title: '示範', description: '說明', path: '/projects/a', structuredData: (author) => ({ author }) });
    expect(document.title).toBe('示範｜個人履歷');
    expect(data()).toBeNull();

    seo.setOwner({
      fullName: '王小明', headline: '工程師', summary: '', story: null, keywords: null,
      location: null, gitHubUrl: null, linkedInUrl: null, highlights: [],
    });
    expect(document.title).toBe('示範｜王小明 — 工程師');
    expect(data().author).toEqual({
      '@type': 'Person', '@id': 'https://example.com/#person', name: '王小明', jobTitle: '工程師', url: 'https://example.com/',
    });

    seo.setPage({ title: SITE_NAME, description: '說明', path: '/' });
    expect(document.title).toBe('王小明 — 工程師');
    expect(data()).toBeNull();
  });
});
