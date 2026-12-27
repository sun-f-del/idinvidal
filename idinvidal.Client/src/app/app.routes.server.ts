import { PrerenderFallback, RenderMode, ServerRoute } from '@angular/ssr';

export const serverRoutes: ServerRoute[] = [
  {
    // 建置後才新增的專案改在瀏覽器渲染
    path: 'projects/:slug',
    renderMode: RenderMode.Prerender,
    fallback: PrerenderFallback.Client,
    async getPrerenderParams() {
      const apiUrl = process.env['PRERENDER_API_URL'];
      if (!apiUrl) {
        return [];
      }
      const response = await fetch(`${apiUrl}/api/projects`);
      if (!response.ok) {
        throw new Error(`無法取得專案列表：HTTP ${response.status}`);
      }
      const projects = (await response.json()) as { slug: string }[];
      return projects.map(({ slug }) => ({ slug }));
    },
  },
  {
    // 職缺連結只給收到連結的人看，不公開列出所有網址代稱，因此不預先產生，只在瀏覽器渲染
    path: 'for/:jobSlug',
    renderMode: RenderMode.Client,
  },
  {
    path: '**',
    renderMode: RenderMode.Prerender,
  },
];
