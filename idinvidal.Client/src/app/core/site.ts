import { InjectionToken } from '@angular/core';

export const SITE_NAME = '個人履歷';

/** 社群分享圖，1200×630。原始檔在 docs/images/og-image.svg。 */
export const SHARE_IMAGE = '/og-image.png';

/** 公開版 PDF 履歷，不含 Email、電話與公司真名。 */
export const CV_URL = '/api/cv.pdf';

/** 建置時抓取資料的 API 網址。只在預渲染時有值，瀏覽器一律使用相對路徑。 */
export const PRERENDER_API_URL = new InjectionToken<string>('PRERENDER_API_URL', {
  factory: () => '',
});

/** 正式網址（不含結尾斜線），用於 canonical。空字串代表不輸出。 */
export const SITE_ORIGIN = new InjectionToken<string>('SITE_ORIGIN', { factory: () => '' });
