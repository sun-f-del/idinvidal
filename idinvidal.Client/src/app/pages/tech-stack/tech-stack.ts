import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ContentService } from '../../core/content.service';
import { loadContent } from '../../core/load-content';
import type { QualityCheck } from '../../core/models';
import { ImageViewer } from '../../shared/image-viewer';
import { LoadMessage } from '../../shared/load-message';
import { LongText } from '../../shared/long-text';
import { PageNav, type PageSection } from '../../shared/page-nav';
import { SeoService } from '../../core/seo.service';

const SECTIONS: PageSection[] = [
  { id: 'stack', label: '技術棧' },
  { id: 'architecture', label: '系統架構' },
  { id: 'quality', label: '品質與安全把關' },
  { id: 'decisions', label: '關鍵決策' },
];

const ARCHITECTURE_TEXT =
  '核心設計是把「可讀寫」跟「可公開」分成兩條路徑：後台用 AppDbContext 連到可讀寫的帳號，能看到所有資料表；' +
  '公開 API 用 PublicDbContext 連到唯讀帳號，只能讀到資料庫 pub schema 裡、手動整理過的檢視（view）。' +
  '這樣即使公開 API 的程式寫錯，資料庫權限本身也不會把未公開的欄位或未發布的內容交出去。';

const CATEGORY_NAMES: Record<QualityCheck['category'], string> = {
  UnitTest: '單元測試',
  IntegrationTest: '整合測試',
  Sast: '源碼掃描',
  Sca: '套件弱點掃描',
  SecretsScan: '密鑰掃描',
  Dast: '動態掃描',
  HostScan: '主機掃描',
};

const STATUS_NAMES: Record<QualityCheck['status'], string> = { Pass: '通過', Warn: '警告', Fail: '失敗' };

@Component({
  selector: 'app-tech-stack',
  imports: [RouterLink, PageNav, ImageViewer, LoadMessage, LongText],
  templateUrl: './tech-stack.html',
  styleUrl: './tech-stack.scss',
})
export class TechStack {
  protected readonly sections = SECTIONS;
  protected readonly architectureText = ARCHITECTURE_TEXT;
  protected readonly categoryNames = CATEGORY_NAMES;
  protected readonly statusNames = STATUS_NAMES;

  private readonly content = inject(ContentService);
  protected readonly qualityChecks = loadContent({
    key: 'quality-checks',
    request: () => this.content.getQualityChecks(),
  });

  constructor() {
    inject(SeoService).setPage({
      title: '技術細節',
      description: '這個履歷網站使用的技術棧、系統架構與關鍵設計決策。',
      path: '/tech-stack',
    });
  }
}
