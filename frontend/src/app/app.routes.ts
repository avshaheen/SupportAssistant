import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'support' },
  {
    path: 'support',
    title: 'Help · Brightcart',
    loadComponent: () => import('./features/support/support-page').then((m) => m.SupportPage),
  },
  {
    path: 'agent',
    title: 'Agent inbox · Brightcart',
    loadComponent: () => import('./features/agent/agent-page').then((m) => m.AgentPage),
  },
  {
    path: 'articles',
    title: 'Articles · Brightcart',
    loadComponent: () => import('./features/articles/articles-page').then((m) => m.ArticlesPage),
  },
  { path: '**', redirectTo: 'support' },
];
