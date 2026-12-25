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
    path: '**',
    renderMode: RenderMode.Prerender,
  },
];
