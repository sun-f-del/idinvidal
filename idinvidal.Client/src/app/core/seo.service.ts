import { DOCUMENT, Injectable, inject } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { Profile } from './models';
import { SHARE_IMAGE, SITE_NAME, SITE_ORIGIN } from './site';

export interface PageInfo {
  /** 頁名，後面會自動加上姓名與職稱。首頁使用 SITE_NAME。 */
  title: string;
  description: string;
  /** 以斜線開頭的路徑。 */
  path: string;
  /** 不希望被搜尋引擎收錄的頁面，例如找不到的專案。 */
  noIndex?: boolean;
  /** schema.org 結構化資料，person 為履歷本人。個人資料載入後才輸出。 */
  structuredData?: (person: object) => object;
}

const MAX_DESCRIPTION = 155;
const STRUCTURED_DATA_ID = 'structured-data';

// 專案還在準備階段，先全面標示不收錄，跟 SeoController.AllowCrawling、PageMetadata.cs 的 AllowCrawling 一起調整。
const ALLOW_CRAWLING = false;

/**
 * 設定每頁的標題、描述、canonical、社群分享資訊與結構化資料。
 * 後端 Hosting/PageMetadata.cs 使用相同的規則，修改時需一起調整。
 */
@Injectable({ providedIn: 'root' })
export class SeoService {
  private readonly document = inject(DOCUMENT);
  private readonly meta = inject(Meta);
  private readonly title = inject(Title);
  private readonly origin = inject(SITE_ORIGIN);
  private owner?: Profile;
  private page?: PageInfo;

  /** 設定履歷本人。個人資料可能比頁面晚載入，因此會重新套用目前的頁面。 */
  setOwner(owner: Profile): void {
    this.owner = owner;
    if (this.page) {
      this.setPage(this.page);
    }
  }

  /** 完整網址，用於結構化資料。 */
  urlOf(path: string): string {
    return this.origin + path;
  }

  setPage(page: PageInfo): void {
    this.page = page;
    const title = this.titleOf(page.title);
    const description = shorten(page.description);

    this.title.setTitle(title);
    this.meta.updateTag({ name: 'description', content: description });
    this.meta.updateTag({ property: 'og:title', content: title });
    this.meta.updateTag({ property: 'og:description', content: description });
    this.meta.updateTag({ property: 'og:type', content: 'website' });
    this.meta.updateTag({ property: 'og:locale', content: 'zh_TW' });

    if (this.owner?.fullName) {
      this.meta.updateTag({ name: 'author', content: this.owner.fullName });
    }
    if (this.owner?.keywords) {
      this.meta.updateTag({ name: 'keywords', content: this.owner.keywords });
    }

    if (page.noIndex || !ALLOW_CRAWLING) {
      this.meta.updateTag({ name: 'robots', content: 'noindex' });
    } else {
      this.meta.removeTag('name="robots"');
    }

    this.setCanonical(page.path);
    const person = this.person();
    this.setStructuredData(person && page.structuredData?.(person));
  }

  private titleOf(name: string): string {
    const owner = this.owner && `${this.owner.fullName} — ${this.owner.headline}`;
    if (name === SITE_NAME) {
      return owner ?? SITE_NAME;
    }
    return `${name}｜${owner ?? SITE_NAME}`;
  }

  /** 各頁使用相同的 @id，搜尋引擎才知道是同一個人。 */
  private person(): object | undefined {
    return this.owner && {
      '@type': 'Person',
      '@id': this.urlOf('/#person'),
      name: this.owner.fullName,
      jobTitle: this.owner.headline,
      url: this.urlOf('/'),
    };
  }

  private setCanonical(path: string): void {
    if (!this.origin) {
      return;
    }
    const url = this.origin + path;
    this.meta.updateTag({ property: 'og:url', content: url });
    // 分享圖必須使用完整網址
    this.meta.updateTag({ property: 'og:image', content: this.origin + SHARE_IMAGE });
    this.meta.updateTag({ property: 'og:image:width', content: '1200' });
    this.meta.updateTag({ property: 'og:image:height', content: '630' });
    this.meta.updateTag({ property: 'og:image:alt', content: SITE_NAME });
    this.meta.updateTag({ name: 'twitter:card', content: 'summary_large_image' });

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
