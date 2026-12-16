import { inject } from '@angular/core';
import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, throwError } from 'rxjs';
import { AccountRole } from '../models/api.models';
import { SessionStore } from '../state/session.store';

/**
 * Which pages each role uses (README §8.5 *Pages and areas*, ADR-042 *Sign-in pages*): one area per role and three
 * sign-in pages, one for students, one for the manager and counter staff, one for the administrator. The guards only
 * steer the UI: the API still refuses a route the account may not use (R16).
 */
export type SignInPage = 'student' | 'staff' | 'admin';

export const HOME: Readonly<Record<AccountRole, string>> = { Student: '/', Manager: '/manage', CounterStaff: '/counter', Administrator: '/admin' };
export const SIGN_IN_PAGE_OF: Readonly<Record<AccountRole, SignInPage>> = { Student: 'student', Manager: 'staff', CounterStaff: 'staff', Administrator: 'admin' };
export const SIGN_IN_PATH: Readonly<Record<SignInPage, string>> = { student: '/sign-in', staff: '/staff/sign-in', admin: '/admin/sign-in' };

/** The role whose area a URL is in: `/manage`, `/counter`, `/admin` and their pages, else the student's. */
export function roleOfUrl(url: string): AccountRole {
  const path = url.split(/[?#]/)[0] + '/';
  if (path.startsWith('/manage/')) return 'Manager';
  if (path.startsWith('/counter/')) return 'CounterStaff';
  if (path.startsWith('/admin/')) return 'Administrator';
  return 'Student';
}

/** Where to go after signing in: the page asked for when it is in the account's own area, else the area's home. */
export function landingFor(role: AccountRole, next: string): string {
  const internal = next.startsWith('/') && !next.startsWith('//');
  return internal && roleOfUrl(next) === role ? next : HOME[role];
}

/** The sign-in page for an area's role, remembering the page asked for. */
function signInFor(router: Router, role: AccountRole, next: string, reason?: 'ended') {
  const queryParams: Record<string, string> = {};
  if (next !== HOME[role]) queryParams['next'] = next;
  if (reason) queryParams['reason'] = reason;
  return router.createUrlTree([SIGN_IN_PATH[SIGN_IN_PAGE_OF[role]]], { queryParams });
}

/** An area's guard: nobody signed in goes to the area's sign-in page; another role goes to its own area. */
export function areaGuard(role: AccountRole): CanActivateFn {
  return (_route, state) => {
    const router = inject(Router);
    return inject(SessionStore).current().pipe(map(account => {
      if (!account) return signInFor(router, role, state.url);
      return account.role === role ? true : router.parseUrl(HOME[account.role]);
    }));
  };
}

/** The sign-in and register pages' guard: someone already signed in goes to their area. */
export const signedOutGuard: CanActivateFn = () => {
  const router = inject(Router);
  return inject(SessionStore).current().pipe(map(account => (account ? router.parseUrl(HOME[account.role]) : true)));
};

/**
 * A 401 from any route but `/auth/...` means the sign-in ended (expired, or signed out in another tab): forget the
 * account and go to the sign-in page of the area the user is in, coming back to the same page afterwards. The error
 * still reaches the page that sent the request.
 */
export const signInEndedInterceptor: HttpInterceptorFn = (request, next) => {
  const router = inject(Router);
  const session = inject(SessionStore);
  return next(request).pipe(catchError((error: unknown) => {
    if (error instanceof HttpErrorResponse && error.status === 401 && !request.url.startsWith('/api/v1/auth/')) {
      // Nobody signed in any more: a request sent before the sign-out (the bell's refresh, D70) or the second of two
      // refused at once. The sign-out, or the first refusal, already chose the page; sending it again would open the
      // sign-in page with `reason=ended`, or make that page its own `next`.
      const signedOut = session.account() === null;
      session.ended();
      const url = router.url;
      const onSignIn = Object.values(SIGN_IN_PATH).includes(url.split(/[?#]/)[0]);
      if (!signedOut && !onSignIn) void router.navigateByUrl(signInFor(router, roleOfUrl(url), url, 'ended'));
    }
    return throwError(() => error);
  }));
};
