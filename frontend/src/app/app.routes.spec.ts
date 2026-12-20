import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { skipWhenReducedMotion } from './app.config';
import { AccountRole } from './core/models/api.models';
import { SessionStore } from './core/state/session.store';
import { account, problem } from '../testing/api-fakes';

// The page map (README §8.5): every URL lands in its area's shell on its page, each area only for its role (B3). The
// session is set before navigating, so the guards ask the API nothing; the pages' requests go to the testing backend
// and are left unanswered: the pages have their own specs.
describe('app routes', () => {
  let harness: RouterTestingHarness;
  const shown = (selector: string) => harness.routeNativeElement!.ownerDocument.querySelector(selector);
  const url = () => TestBed.inject(Router).url;
  const signedInAs = (role: AccountRole) => TestBed.inject(SessionStore).signedIn(account({ role }));
  const signedOut = () => TestBed.inject(SessionStore).ended();

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter(routes, withComponentInputBinding())]
    });
    harness = await RouterTestingHarness.create();
  });

  // The first visit to an area loads its chunk (the manager's carries the charts): in a busy full run that took more than
  // vitest's 5 s for /manage and /manage/menus, so this table gets 20 s.
  it.each([
    ['/', 'Student', 'cc-student-shell', 'cc-student-menu-page'],
    ['/week', 'Student', 'cc-student-shell', 'cc-week-page'],
    ['/ticket', 'Student', 'cc-student-shell', 'cc-ticket-page'],
    ['/orders', 'Student', 'cc-student-shell', 'cc-my-orders-page'],
    ['/orders/0195b000-0000-7000-8000-000000000001', 'Student', 'cc-student-shell', 'cc-order-page'],
    ['/wallet', 'Student', 'cc-student-shell', 'cc-wallet-page'],
    ['/notifications', 'Student', 'cc-student-shell', 'cc-notifications-page'],
    ['/spending', 'Student', 'cc-student-shell', 'cc-spending-page'],
    ['/me', 'Student', 'cc-student-shell', 'cc-me-page'],
    ['/manage', 'Manager', 'cc-staff-shell', 'cc-today-page'],
    ['/manage/menus', 'Manager', 'cc-staff-shell', 'cc-menus-page'],
    ['/manage/dishes', 'Manager', 'cc-staff-shell', 'cc-dishes-page'],
    ['/manage/forecast', 'Manager', 'cc-staff-shell', 'cc-forecast-page'],
    ['/manage/reports', 'Manager', 'cc-staff-shell', 'cc-reports-page'],
    ['/manage/profile', 'Manager', 'cc-staff-shell', 'cc-staff-profile-page'],
    ['/counter', 'CounterStaff', 'cc-staff-shell', 'cc-counter-page'],
    ['/counter/profile', 'CounterStaff', 'cc-staff-shell', 'cc-staff-profile-page'],
    ['/admin', 'Administrator', 'cc-staff-shell', 'cc-staff-accounts-page'],
    ['/admin/students', 'Administrator', 'cc-staff-shell', 'cc-students-page'],
    ['/admin/audit', 'Administrator', 'cc-staff-shell', 'cc-audit-page'],
    ['/admin/profile', 'Administrator', 'cc-staff-shell', 'cc-staff-profile-page']
  ] as const)('given the URL %s and a %s signed in, when opened, then %s shows %s', async (path, role, shell, page) => {
    signedInAs(role);

    await harness.navigateByUrl(path);

    expect(url()).toBe(path);
    expect(shown(shell)).not.toBeNull();
    expect(shown(page)).not.toBeNull();
  }, 20_000);

  it.each([
    ['/sign-in', 'cc-sign-in-page', 'Sign in'],
    ['/staff/sign-in', 'cc-sign-in-page', 'Staff sign-in'],
    ['/admin/sign-in', 'cc-sign-in-page', 'Administrator sign-in'],
    ['/register', 'cc-register-page', 'Create an account'],
    ['/forgot-password', 'cc-forgot-password-page', 'Forgot your password?']
  ])('given nobody signed in, when opening %s, then %s shows %s without a shell', async (path, page, heading) => {
    signedOut();

    await harness.navigateByUrl(path);

    expect(url()).toBe(path);
    expect(shown(page)).not.toBeNull();
    expect(shown('h1')!.textContent).toContain(heading);
    expect(shown('cc-student-shell')).toBeNull();
    expect(shown('cc-staff-shell')).toBeNull();
  });

  it.each([
    ['/orders', '/sign-in?next=%2Forders'],
    ['/spending', '/sign-in?next=%2Fspending'],
    ['/', '/sign-in'],
    ['/manage/menus', '/staff/sign-in?next=%2Fmanage%2Fmenus'],
    ['/counter', '/staff/sign-in'],
    ['/admin', '/admin/sign-in']
  ])('given nobody signed in, when opening %s, then it goes to %s', async (path, signIn) => {
    signedOut();

    await harness.navigateByUrl(path);

    expect(url()).toBe(signIn);
  });

  it.each([
    ['Student', '/manage', '/'],
    ['Student', '/admin', '/'],
    ['Manager', '/orders', '/manage'],
    ['Manager', '/spending', '/manage'],
    ['CounterStaff', '/spending', '/counter'],
    ['Manager', '/counter', '/manage'],
    ['CounterStaff', '/manage/menus', '/counter'],
    ['Administrator', '/', '/admin']
  ] as const)('given a %s signed in, when opening %s, then it goes to their own area at %s', async (role, path, home) => {
    signedInAs(role);

    await harness.navigateByUrl(path);

    expect(url()).toBe(home);
  });

  it.each([
    ['Student', '/sign-in', '/'],
    ['Manager', '/staff/sign-in', '/manage'],
    ['Student', '/register', '/'],
    ['Student', '/forgot-password', '/']
  ] as const)('given a %s signed in, when opening %s, then it goes to %s', async (role, path, home) => {
    signedInAs(role);

    await harness.navigateByUrl(path);

    expect(url()).toBe(home);
  });

  it('given the session not known yet, when opening a page, then the guard asks the API who is signed in', async () => {
    const http = TestBed.inject(HttpTestingController);

    const navigation = harness.navigateByUrl('/me');
    await vi.waitFor(() => http.expectOne('/api/v1/auth/me').flush(account()));
    await navigation;

    expect(url()).toBe('/me');
    expect(TestBed.inject(SessionStore).account()?.name).toBe('Ana Pop (SYNTHETIC)');
  });

  it('given the session not known yet, when the API says nobody is signed in, then the page asked for waits behind sign-in', async () => {
    const http = TestBed.inject(HttpTestingController);

    const navigation = harness.navigateByUrl('/ticket');
    await vi.waitFor(() => http.expectOne('/api/v1/auth/me').flush(problem('Auth.SignInRequired', 401).body, problem('Auth.SignInRequired', 401).init));
    await navigation;

    expect(url()).toBe('/sign-in?next=%2Fticket');
  });

  it('given an unknown URL, when opened, then it goes to the menu', async () => {
    signedInAs('Student');

    await harness.navigateByUrl('/nowhere');

    expect(url()).toBe('/');
    expect(shown('cc-student-menu-page')).not.toBeNull();
  });

  it('given My orders, when opened, then the document title names the page', async () => {
    signedInAs('Student');

    await harness.navigateByUrl('/orders');

    expect(document.title).toBe('My orders | CampusCanteen');
  });

  it('given Spending, when opened, then the document title names the page', async () => {
    signedInAs('Student');

    await harness.navigateByUrl('/spending');

    expect(document.title).toBe('Spending | CampusCanteen');
  });

  it('given the staff sign-in, when opened, then the document title names the page', async () => {
    signedOut();

    await harness.navigateByUrl('/staff/sign-in');

    expect(document.title).toBe('Staff sign-in | CampusCanteen');
  });
});

describe('skipWhenReducedMotion', () => {
  const transition = () => ({ skipped: false, skipTransition() { this.skipped = true; } });
  const original = window.matchMedia;
  const prefers = (reduce: boolean) => {
    window.matchMedia = ((query: string) => ({ matches: reduce && query.includes('reduce') })) as unknown as typeof window.matchMedia;
  };

  afterEach(() => window.matchMedia = original);

  it('given the device asks for reduced motion, when a page transition starts, then it is skipped', () => {
    prefers(true);
    const view = transition();

    skipWhenReducedMotion({ transition: view });

    expect(view.skipped).toBe(true);
  });

  it('given no motion preference, when a page transition starts, then it runs', () => {
    prefers(false);
    const view = transition();

    skipWhenReducedMotion({ transition: view });

    expect(view.skipped).toBe(false);
  });
});
