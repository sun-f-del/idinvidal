import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LongText } from '../../shared/long-text';
import { PageNav, type PageSection } from '../../shared/page-nav';
import { SeoService } from '../../core/seo.service';

const SECTIONS: PageSection[] = [
  { id: 'what', label: '這是什麼' },
  { id: 'features', label: '功能一覽' },
  { id: 'ai', label: '與 AI 合作' },
];

// TODO：面試後補充 —— 這個系統要解決的求職痛點是什麼，為什麼不用現成的履歷產生器
const WHAT_TEXT =
  '一個自己從零打造的履歷網站，包含公開給面試官看的前台，以及只有自己能用的後台管理系統。' +
  '內容（經歷、專案、技能）都存在資料庫裡，前台與可下載的 PDF 履歷同一份資料來源，不用兩邊手動對齊。';

const AI_TEXT =
  '整個系統是跟 Claude Code 合作開發的：我負責提出需求、拿主意（例如要不要做某個功能、資料要不要公開、犧牲哪些範圍），' +
  'AI 負責把決定落地成程式碼、測試與遷移腳本。這讓我能把時間花在想清楚「要做什麼、為什麼這樣做」，而不是卡在重複性的實作細節上，' +
  '單人也能在短時間內做出一個有後台、有測試、有 CI 等級把關的完整系統。';
// TODO：面試後補充 —— 具體的合作方式、印象深刻的一次來回、怎麼把關 AI 寫的程式碼

@Component({
  selector: 'app-about-site',
  imports: [RouterLink, PageNav, LongText],
  templateUrl: './about-site.html',
  styleUrl: './about-site.scss',
})
export class AboutSite {
  protected readonly sections = SECTIONS;
  protected readonly whatText = WHAT_TEXT;
  protected readonly aiText = AI_TEXT;

  constructor() {
    inject(SeoService).setPage({
      title: '關於這個網站',
      description: '這個履歷網站本身是怎麼設計與開發出來的，以及開發過程中如何與 AI 協作。',
      path: '/about-this-site',
    });
  }
}
