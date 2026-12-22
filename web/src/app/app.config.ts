import { ViewportScroller } from '@angular/common';
import { ApplicationConfig, inject, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { provideRouter, withInMemoryScrolling } from '@angular/router';
import { routes } from './app.routes';
import { deviceKeyInterceptor } from './core/device-key';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    // anchorScrolling: links like /#how scroll to id="how". scrollPositionRestoration: new pages start at the top.
    provideRouter(routes, withInMemoryScrolling({ anchorScrolling: 'enabled', scrollPositionRestoration: 'enabled' })),
    // Angular ignores CSS scroll-margin, so keep an anchor target below the sticky UAT banner (0 in production).
    provideAppInitializer(() =>
      inject(ViewportScroller).setOffset(() => [
        0,
        parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--env-banner-height')) || 0,
      ]),
    ),
    provideHttpClient(withFetch(), withInterceptors([deviceKeyInterceptor])), // makes HttpClient injectable app-wide
  ],
};
