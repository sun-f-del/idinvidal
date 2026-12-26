import { provideHttpClient, withFetch } from '@angular/common/http';
import { ApplicationConfig, DOCUMENT, inject, provideBrowserGlobalErrorListeners } from '@angular/core';
import {
  provideClientHydration,
  withEventReplay,
  withNoHttpTransferCache,
} from '@angular/platform-browser';
import { RouteReuseStrategy, provideRouter, withInMemoryScrolling } from '@angular/router';

import { routes } from './app.routes';
import { ReloadOnParamChange } from './core/route-reuse';
import { SITE_ORIGIN } from './core/site';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withInMemoryScrolling({ scrollPositionRestoration: 'enabled', anchorScrolling: 'enabled' })),
    { provide: RouteReuseStrategy, useClass: ReloadOnParamChange },
    provideHttpClient(withFetch()),
    // 資料由 loadContent 交給瀏覽器，不使用內建的 HTTP 快取
    provideClientHydration(withEventReplay(), withNoHttpTransferCache()),
    { provide: SITE_ORIGIN, useFactory: () => inject(DOCUMENT).location.origin },
  ],
};
