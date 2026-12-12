import { Routes } from '@angular/router';

// Each route maps a URL path to a page component. `title` sets the browser tab text.
// loadComponent = lazy: that page's code only downloads when someone visits it.
export const routes: Routes = [
  {
    path: '',
    title: 'C1X',
    loadComponent: () => import('./pages/home/home').then((m) => m.Home),
  },
  {
    path: 'tote-wall',
    title: 'Tote storage wall · C1X',
    loadComponent: () => import('./pages/tote-wall/tote-wall').then((m) => m.ToteWall),
  },
  {
    path: 'share',
    title: 'Show us your build · C1X',
    loadComponent: () => import('./pages/share/share').then((m) => m.Share),
  },
  {
    path: 'support',
    title: 'Support · C1X',
    loadComponent: () => import('./pages/support/support').then((m) => m.Support),
  },
  {
    path: '**',
    title: 'Page not found · C1X',
    loadComponent: () => import('./pages/not-found/not-found').then((m) => m.NotFound),
  },
];
