import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: '個人履歷',
    loadComponent: () => import('./pages/home/home').then((m) => m.Home),
  },
  {
    path: 'experience',
    title: '工作經歷',
    loadComponent: () => import('./pages/experience/experience').then((m) => m.Experience),
  },
  {
    path: 'skills',
    title: '技能',
    loadComponent: () => import('./pages/skills/skills').then((m) => m.Skills),
  },
  {
    path: 'projects',
    title: '專案',
    loadComponent: () => import('./pages/projects/projects').then((m) => m.Projects),
  },
  {
    path: 'projects/:slug',
    title: '專案',
    loadComponent: () =>
      import('./pages/project-detail/project-detail').then((m) => m.ProjectDetailPage),
  },
  {
    path: 'qualifications',
    title: '學歷與證照',
    loadComponent: () =>
      import('./pages/qualifications/qualifications').then((m) => m.Qualifications),
  },
  { path: '**', redirectTo: '' },
];
