import { HttpInterceptorFn, provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, mergeApplicationConfig } from '@angular/core';
import { provideServerRendering, withRoutes } from '@angular/ssr';
import { appConfig } from './app.config';
import { serverRoutes } from './app.routes.server';
import { PRERENDER_API_URL, SITE_ORIGIN } from './core/site';

const apiUrl = process.env['PRERENDER_API_URL'] ?? '';

const prerenderApiInterceptor: HttpInterceptorFn = (request, next) =>
  next(request.clone({ url: apiUrl + request.url }));

const serverConfig: ApplicationConfig = {
  providers: [
    provideServerRendering(withRoutes(serverRoutes)),
    provideHttpClient(withFetch(), withInterceptors([prerenderApiInterceptor])),
    { provide: PRERENDER_API_URL, useValue: apiUrl },
    { provide: SITE_ORIGIN, useValue: process.env['SITE_URL'] ?? '' },
  ],
};

export const config = mergeApplicationConfig(appConfig, serverConfig);
