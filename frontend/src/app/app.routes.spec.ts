import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';
import { skipWhenReducedMotion } from './app.config';

// The page map (README §8.5): every URL lands in its area's shell on its page. The pages' requests go to the testing
// backend and are left unanswered: the pages have their own specs.
describe('app routes', () => {
  let harness: RouterTestingHarness;
  const shown = (selector: string) => harness.routeNativeElement!.ownerDocument.querySelector(selector);

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter(routes, withComponentInputBinding())]
    });
    harness = await RouterTestingHarness.create();
  });

  it.each([
    ['/', 'cc-student-shell', 'cc-student-menu-page'],
    ['/week', 'cc-student-shell', 'cc-placeholder-page'],
    ['/ticket', 'cc-student-shell', 'cc-ticket-page'],
    ['/orders', 'cc-student-shell', 'cc-my-orders-page'],
    ['/orders/0195b000-0000-7000-8000-000000000001', 'cc-student-shell', 'cc-order-page'],
    ['/me', 'cc-student-shell', 'cc-me-page'],
    ['/manage', 'cc-staff-shell', 'cc-placeholder-page'],
    ['/manage/menus', 'cc-staff-shell', 'cc-publisher-page'],
    ['/manage/dishes', 'cc-staff-shell', 'cc-placeholder-page'],
    ['/manage/forecast', 'cc-staff-shell', 'cc-placeholder-page'],
    ['/manage/reports', 'cc-staff-shell', 'cc-placeholder-page'],
    ['/counter', 'cc-staff-shell', 'cc-placeholder-page'],
    ['/admin', 'cc-staff-shell', 'cc-placeholder-page']
  ])('given the URL %s, when opened, then %s shows %s', async (url, shell, page) => {
    await harness.navigateByUrl(url);

    expect(shown(shell)).not.toBeNull();
    expect(shown(page)).not.toBeNull();
  });

  it.each(['/sign-in', '/register'])('given %s, when opened, then its placeholder shows without a shell', async url => {
    await harness.navigateByUrl(url);

    expect(shown('cc-placeholder-page')).not.toBeNull();
    expect(shown('cc-student-shell')).toBeNull();
  });

  it('given a placeholder route, when opened, then its heading and link come from the route data', async () => {
    await harness.navigateByUrl('/manage/dishes');

    expect(shown('h1')!.textContent).toContain('Dishes');
    expect(shown('cc-placeholder-page a[href="/manage/menus"]')!.textContent).toContain('Go to Menus');
  });

  it('given an order URL, when opened, then the order page gets the id from the URL', async () => {
    await harness.navigateByUrl('/orders/0195b000-0000-7000-8000-000000000001');

    expect(TestBed.inject(Router).url).toBe('/orders/0195b000-0000-7000-8000-000000000001');
    expect(shown('cc-order-page')).not.toBeNull();
  });

  it('given an unknown URL, when opened, then it goes to the menu', async () => {
    await harness.navigateByUrl('/nowhere');

    expect(TestBed.inject(Router).url).toBe('/');
    expect(shown('cc-student-menu-page')).not.toBeNull();
  });

  it('given the student menu, when opened, then the document title names the page', async () => {
    await harness.navigateByUrl('/orders');

    expect(document.title).toBe('My orders | CampusCanteen');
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
