import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { landingFor, roleOfUrl, signInEndedInterceptor } from './access';
import { SessionStore } from '../state/session.store';
import { account, problem } from '../../../testing/api-fakes';

@Component({ selector: 'cc-page-stub', template: 'page' })
class PageStubComponent {}

// The guards are tested through the real routes in app.routes.spec.ts; here the pure helpers and the 401 interceptor.
describe('roleOfUrl', () => {
  it.each([
    ['/', 'Student'], ['/orders/abc', 'Student'], ['/ticket?x=1', 'Student'], ['/manager', 'Student'],
    ['/manage', 'Manager'], ['/manage/menus#top', 'Manager'], ['/counter', 'CounterStaff'], ['/admin', 'Administrator']
  ])('given %s, when finding its area, then it is the %s area', (url, role) => {
    expect(roleOfUrl(url)).toBe(role);
  });
});

describe('landingFor', () => {
  it.each([
    ['Student', '/orders', '/orders'],
    ['Student', '', '/'],
    ['Student', '/manage', '/'],
    ['Student', '//evil.example/orders', '/'],
    ['Student', 'https://evil.example', '/'],
    ['Manager', '/manage/reports', '/manage/reports'],
    ['CounterStaff', '/', '/counter'],
    ['Administrator', '/admin', '/admin']
  ] as const)('given a %s and next %s, when landing, then it is %s', (role, next, landing) => {
    expect(landingFor(role, next)).toBe(landing);
  });
});

describe('signInEndedInterceptor', () => {
  let harness: RouterTestingHarness;
  let http: HttpTestingController;
  const url = () => TestBed.inject(Router).url;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([signInEndedInterceptor])), provideHttpClientTesting(), provideRouter([
        { path: 'orders', component: PageStubComponent },
        { path: 'manage/menus', component: PageStubComponent },
        { path: 'sign-in', component: PageStubComponent },
        { path: 'staff/sign-in', component: PageStubComponent }
      ])]
    });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create();
  });

  afterEach(() => http.verify());

  it.each([
    ['/orders', '/sign-in?next=%2Forders&reason=ended'],
    ['/manage/menus', '/staff/sign-in?next=%2Fmanage%2Fmenus&reason=ended']
  ])('given a page at %s, when a request answers 401, then the session ends and %s opens, and the page still gets the error', async (page, signIn) => {
    await harness.navigateByUrl(page);
    TestBed.inject(SessionStore).signedIn(account());
    let status = 0;

    TestBed.inject(HttpClient).get('/api/v1/me/orders').subscribe({ error: (error: { status: number }) => status = error.status });
    http.expectOne('/api/v1/me/orders').flush(problem('Auth.SignInRequired', 401).body, problem('Auth.SignInRequired', 401).init);
    await harness.fixture.whenStable();

    expect(url()).toBe(signIn);
    expect(TestBed.inject(SessionStore).account()).toBeNull();
    expect(status).toBe(401);
  });

  it('given two requests refused at once, when the second answers on the sign-in page the first opened, then that page stays as it is', async () => {
    await harness.navigateByUrl('/orders');
    TestBed.inject(SessionStore).signedIn(account());
    const refused = problem('Auth.SignInRequired', 401);
    const client = TestBed.inject(HttpClient);
    client.get('/api/v1/me/orders').subscribe({ error: () => undefined });
    client.get('/api/v1/me/notifications').subscribe({ error: () => undefined });

    http.expectOne('/api/v1/me/orders').flush(refused.body, refused.init);
    await harness.fixture.whenStable();
    http.expectOne('/api/v1/me/notifications').flush(refused.body, refused.init);
    await harness.fixture.whenStable();

    expect(url()).toBe('/sign-in?next=%2Forders&reason=ended');
  });

  it('given a student who just signed out, when a request sent before it answers 401, then the page the sign-out opened stays', async () => {
    await harness.navigateByUrl('/orders');
    TestBed.inject(SessionStore).signedIn(account());
    TestBed.inject(HttpClient).get('/api/v1/me/notifications').subscribe({ error: () => undefined });
    TestBed.inject(SessionStore).ended();
    const refused = problem('Auth.SignInRequired', 401);

    http.expectOne('/api/v1/me/notifications').flush(refused.body, refused.init);
    await harness.fixture.whenStable();

    expect(url()).toBe('/orders');
  });

  it('given a wrong password, when the sign-in answers 401, then the page stays', async () => {
    await harness.navigateByUrl('/sign-in');

    TestBed.inject(HttpClient).post('/api/v1/auth/sign-in', {}).subscribe({ error: () => undefined });
    http.expectOne('/api/v1/auth/sign-in').flush(problem('Account.InvalidCredentials', 401).body, problem('Account.InvalidCredentials', 401).init);
    await harness.fixture.whenStable();

    expect(url()).toBe('/sign-in');
  });

  it('given another role, when a request answers 403, then the page stays signed in', async () => {
    await harness.navigateByUrl('/orders');
    TestBed.inject(SessionStore).signedIn(account());

    TestBed.inject(HttpClient).get('/api/v1/reports/daily').subscribe({ error: () => undefined });
    http.expectOne('/api/v1/reports/daily').flush(problem('Auth.Forbidden', 403).body, problem('Auth.Forbidden', 403).init);
    await harness.fixture.whenStable();

    expect(url()).toBe('/orders');
    expect(TestBed.inject(SessionStore).account()).not.toBeNull();
  });
});
