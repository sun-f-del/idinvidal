import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./pages/home/home').then((m) => m.Home),
  },
  {
    // 依職缺調整首頁標題與精選專案順序，經歷事實不變
    path: 'for/:jobSlug',
    loadComponent: () => import('./pages/home/home').then((m) => m.Home),
  },
  {
    path: 'experience',
    loadComponent: () => import('./pages/experience/experience').then((m) => m.Experience),
  },
  {
    path: 'skills',
    loadComponent: () => import('./pages/skills/skills').then((m) => m.Skills),
  },
  {
    path: 'projects',
    loadComponent: () => import('./pages/projects/projects').then((m) => m.Projects),
  },
  {
    path: 'projects/:slug',
    loadComponent: () =>
      import('./pages/project-detail/project-detail').then((m) => m.ProjectDetailPage),
  },
  {
    // 已併入經歷頁，保留舊網址
    path: 'qualifications',
    redirectTo: 'experience',
  },
  {
    path: 'contact',
    loadComponent: () => import('./pages/contact/contact').then((m) => m.Contact),
  },
  {
    path: 'about-this-site',
    loadComponent: () => import('./pages/about-site/about-site').then((m) => m.AboutSite),
  },
  {
    path: 'tech-stack',
    loadComponent: () => import('./pages/tech-stack/tech-stack').then((m) => m.TechStack),
  },
  {
    path: '**',
    loadComponent: () => import('./pages/not-found/not-found').then((m) => m.NotFound),
  },
];
