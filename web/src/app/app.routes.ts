import { inject } from '@angular/core';
import { Router, Routes } from '@angular/router';
import { map, take } from 'rxjs';
import { PlansService } from './core/plans.service';
import { drawsItsSteps, stepsOnBuildPage } from './core/draws-its-steps';
import { notInProduction } from './core/not-in-production';
import { openEmailedLink } from './core/open-emailed-link';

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
    title: 'Legal and privacy · Cut Once',
    // Waits for the list, so the Paid plans section is in place before a jump to a section below it.
    resolve: { plans: () => inject(PlansService).plans$ },
    loadComponent: () => import('./pages/legal/legal').then((m) => m.Legal),
  },
  {
    path: 'privacy', // Privacy is a section of Legal (EP-Paid-Plans/ST-05)
    redirectTo: () => inject(Router).createUrlTree(['/legal'], { fragment: 'privacy' }),
  },
  {
    path: 'resend',
    title: 'Get my plans back · Cut Once',
    loadComponent: () => import('./pages/resend/resend').then((m) => m.Resend),
  },
  {
    // An emailed link. The guard sends a good one on; only a dead one draws this 404.
    path: 'unlock/:token',
    title: 'Page not found · Cut Once',
    canActivate: [openEmailedLink],
    loadComponent: () => import('./pages/not-found/not-found').then((m) => m.NotFound),
  },
  {
    path: 'about',
    title: 'About · Cut Once',
    loadComponent: () => import('./pages/about/about').then((m) => m.About),
  },
  {
    path: 'drawing-test', // only for browser tests (EP-Drawings/ST-01); nothing links to it
    title: 'Drawing test · Cut Once',
    canMatch: [notInProduction],
    loadComponent: () => import('./pages/drawing-test/drawing-test').then((m) => m.DrawingTest),
  },
  {
    path: 'plans',
    title: 'Woodworking Plans · Cut Once',
    loadComponent: () => import('./pages/plans/plans').then((m) => m.PlansPage),
  },

  {
    path: 'support',
    title: 'Support · Cut Once',
    loadComponent: () => import('./pages/support/support').then((m) => m.Support),
  },
  {
    // "Show us your build" (EP-Site-Shell/ST-17). It decides for itself whether it is live: a 404 while no paid plan is listed.
    path: 'share',
    title: () =>
      inject(PlansService).plans$.pipe(
        // The page's own rule, so the tab never names a page that isn't there.
        map((plans) => (plans.length && !plans.some((p) => p.access === 'paid') ? 'Page not found · Cut Once' : 'Show us your build · Cut Once')),
        take(1),
      ),
    loadComponent: () => import('./pages/share-build/share-build').then((m) => m.ShareBuild),
  },
  {
    path: ':planId/build/save',
    title: 'Save your build · Cut Once',
    loadComponent: () => import('./pages/save-build/save-build').then((m) => m.SaveBuildPage),
  },
  {
    // The build page of a plan that draws its own steps (PE-D40): the step player is on it.
    path: ':planId/build',
    canMatch: [drawsItsSteps],
    loadComponent: () => import('./pages/build/drawn-build').then((m) => m.DrawnBuild),
  },
  {
    // A plan's build page (EP-Builds-and-Guide/ST-01). It decides for itself whether it is live: a 404 in production until the plan's answer has step captions and a board layout.
    path: ':planId/build',
    loadComponent: () => import('./pages/build/build').then((m) => m.BuildPage),
  },
  {
    // A plan's step player (EP-Builds-and-Guide/ST-03): live under the build page's rule, a 404 otherwise.
    path: ':planId/build/steps',
    canMatch: [stepsOnBuildPage],
    loadComponent: () => import('./pages/steps/steps').then((m) => m.StepsPage),
  },
  {
    path: ':planId',
    canMatch: [drawsItsSteps],
    loadComponent: () => import('./pages/plan/drawn-plan').then((m) => m.DrawnPlan),
  },
  {
    // Any one-word address: a live plan's page, or the 404 when it isn't one (EP-Plan-Page/ST-01). Pages with
    // their own word go above this: `legal`, `about`, `plans`, `support`, `privacy`, `resend`, `share`, and no plan may use one as its id. No `title`: the page sets its own from the plan's name.
    path: ':planId',
    loadComponent: () => import('./pages/plan/plan').then((m) => m.PlanPage),
  },
  {
    path: '**',
    title: 'Page not found · Cut Once',
    loadComponent: () => import('./pages/not-found/not-found').then((m) => m.NotFound),
  },
];
