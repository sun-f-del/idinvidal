import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ImageViewer } from '../../shared/image-viewer';
import { LongText } from '../../shared/long-text';
import { PageNav, type PageSection } from '../../shared/page-nav';
import { SeoService } from '../../core/seo.service';

const SECTIONS: PageSection[] = [
  { id: 'stack', label: '技術棧' },
  { id: 'architecture', label: '系統架構' },
  { id: 'decisions', label: '關鍵決策' },
];

const ARCHITECTURE_TEXT =
  '核心設計是把「可讀寫」跟「可公開」分成兩條路徑：後台用 AppDbContext 連到可讀寫的帳號，能看到所有資料表；' +
  '公開 API 用 PublicDbContext 連到唯讀帳號，只能讀到資料庫 pub schema 裡、手動整理過的檢視（view）。' +
  '這樣即使公開 API 的程式寫錯，資料庫權限本身也不會把未公開的欄位或未發布的內容交出去。';

@Component({
  selector: 'app-tech-stack',
  imports: [RouterLink, PageNav, ImageViewer, LongText],
  templateUrl: './tech-stack.html',
  styleUrl: './tech-stack.scss',
})
export class TechStack {
  protected readonly sections = SECTIONS;
  protected readonly architectureText = ARCHITECTURE_TEXT;

  constructor() {
    inject(SeoService).setPage({
      title: '技術細節',
      description: '這個履歷網站使用的技術棧、系統架構與關鍵設計決策。',
      path: '/tech-stack',
    });
  }
}
