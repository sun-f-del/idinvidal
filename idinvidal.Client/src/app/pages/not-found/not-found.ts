import { Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { SeoService } from '../../core/seo.service';

@Component({
  selector: 'app-not-found',
  imports: [RouterLink],
  template: `
    <h1>找不到這個頁面</h1>
    <p>網址可能有誤，或內容已經移除。</p>
    <p><a routerLink="/">回首頁</a></p>
  `,
})
export class NotFound {
  constructor() {
    inject(SeoService).setPage({
      title: '找不到頁面',
      description: '找不到這個頁面。',
      path: inject(Router).url,
      noIndex: true,
    });
  }
}
