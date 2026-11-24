import { ApplicationConfig } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { signInEndedInterceptor } from './core/auth/access';
import { provideRouter, withComponentInputBinding, withInMemoryScrolling, withViewTransitions } from '@angular/router';
import { routes } from './app.routes';

/** Skips the page cross-fade for anyone who asked their device for less motion (WCAG 2.3.3). */
export function skipWhenReducedMotion({ transition }: { transition: { skipTransition(): void } }): void {
  if (typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches) transition.skipTransition();
}

export const appConfig: ApplicationConfig = {
  providers: [
    // A 401 on a page's request sends the user to the sign-in page (D42, step B3).
    provideHttpClient(withInterceptors([signInEndedInterceptor])),
    provideRouter(
      routes,
      // Route params and data become page inputs (`id` of /orders/:id, a placeholder's text, a staff shell's area).
      withComponentInputBinding(),
      withInMemoryScrolling({ scrollPositionRestoration: 'enabled' }),
      withViewTransitions({ onViewTransitionCreated: skipWhenReducedMotion })
    )
  ]
};
