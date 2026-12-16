import { Routes } from '@angular/router';
import { draftRoute } from './drafts/draft-route';

// Each route maps a URL path to a page component. `title` sets the browser tab text.
// loadComponent = lazy: that page's code only downloads when someone visits it.
export const routes: Routes = [
  {
    path: '',
    title: 'Woodworking Plans, Drawn to Your Numbers · Cut Once',
    loadComponent: () => import('./pages/home/home').then((m) => m.Home),
  },
  {
    path: 'legal',
    title: 'Legal · C1X',
    loadComponent: () => import('./pages/legal/legal').then((m) => m.Legal),
  },
  {
    path: 'about',
    title: 'About · Cut Once',
    loadComponent: () => import('./pages/about/about').then((m) => m.About),
  },
  {
    path: 'drawing-test', // only for browser tests (EP-Drawings/ST-01); nothing links to it
    title: 'Drawing test · C1X',
    loadComponent: () => import('./pages/drawing-test/drawing-test').then((m) => m.DrawingTest),
  },
  {
    path: 'draft-test', // only for browser tests (EP-Site-Shell/CR-13); a draft page: 404 in production
    title: 'Draft test · C1X',
    canMatch: [draftRoute],
    loadComponent: () => import('./pages/draft-test/draft-test').then((m) => m.DraftTest),
  },
  {
    path: 'plans',
    title: 'Woodworking Plans · Cut Once',
    loadComponent: () => import('./pages/plans/plans').then((m) => m.PlansPage),
  },
  {
    path: 'support',
    title: 'Support · C1X',
    loadComponent: () => import('./pages/support/support').then((m) => m.Support),
  },
  {
    // Any one-word address: a live plan's page, or the 404 when it isn't one (EP-Plan-Page/ST-01). Pages with
    // their own word go above this. No `title`: the page sets its own from the plan's name.
    path: ':planId',
    loadComponent: () => import('./pages/plan/plan').then((m) => m.PlanPage),
  },
  {
    path: '**',
    title: 'Page not found · C1X',
    loadComponent: () => import('./pages/not-found/not-found').then((m) => m.NotFound),
  },
];
