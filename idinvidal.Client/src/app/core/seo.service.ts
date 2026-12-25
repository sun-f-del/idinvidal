import { DOCUMENT, Injectable, inject } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { SITE_NAME, SITE_ORIGIN } from './site';

export interface PageInfo {
  title: string;
  description: string;
  /** 以斜線開頭的路徑。 */
  path: string;
  /** 不希望被搜尋引擎收錄的頁面，例如找不到的專案。 */
  noIndex?: boolean;
  /** schema.org 結構化資料。 */
  structuredData?: object;
}

const MAX_DESCRIPTION = 155;
const STRUCTURED_DATA_ID = 'structured-data';

/** 設定每頁的標題、描述、canonical、社群分享資訊與結構化資料。 */
@Injectable({ providedIn: 'root' })
export class SeoService {
  private readonly document = inject(DOCUMENT);
  private readonly meta = inject(Meta);
  private readonly title = inject(Title);
  private readonly origin = inject(SITE_ORIGIN);

  setPage(page: PageInfo): void {
    const title = page.title === SITE_NAME ? SITE_NAME : `${page.title}｜${SITE_NAME}`;
    const description = shorten(page.description);

    this.title.setTitle(title);
    this.meta.updateTag({ name: 'description', content: description });
    this.meta.updateTag({ property: 'og:title', content: title });
    this.meta.updateTag({ property: 'og:description', content: description });
    this.meta.updateTag({ property: 'og:type', content: 'website' });
    this.meta.updateTag({ property: 'og:locale', content: 'zh_TW' });

    if (page.noIndex) {
      this.meta.updateTag({ name: 'robots', content: 'noindex' });
    } else {
      this.meta.removeTag('name="robots"');
    }

    this.setCanonical(page.path);
    this.setStructuredData(page.structuredData);
  }

  private setCanonical(path: string): void {
    if (!this.origin) {
      return;
    }
    const url = this.origin + path;
    this.meta.updateTag({ property: 'og:url', content: url });

    let link = this.document.head.querySelector<HTMLLinkElement>('link[rel="canonical"]');
    if (!link) {
      link = this.document.createElement('link');
      link.setAttribute('rel', 'canonical');
      this.document.head.appendChild(link);
    }
    link.setAttribute('href', url);
  }

  private setStructuredData(data: object | undefined): void {
    this.document.getElementById(STRUCTURED_DATA_ID)?.remove();
    if (!data) {
      return;
    }
    const script = this.document.createElement('script');
    script.id = STRUCTURED_DATA_ID;
    script.type = 'application/ld+json';
    // 跳脫 <，避免內容中的 </script> 提前結束標籤
    script.textContent = JSON.stringify(data).replace(/</g, '\\u003c');
    this.document.head.appendChild(script);
  }
}

function shorten(text: string): string {
  const singleLine = text.replace(/\s+/g, ' ').trim();
  return singleLine.length <= MAX_DESCRIPTION
    ? singleLine
    : `${singleLine.slice(0, MAX_DESCRIPTION - 1)}…`;
}
