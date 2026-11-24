import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SignInPageComponent } from './sign-in-page.component';
import { AccountRole } from '../../core/models/api.models';
import { SessionStore } from '../../core/state/session.store';
import { account, problem } from '../../../testing/api-fakes';

@Component({ selector: 'cc-page-stub', template: 'area' })
class PageStub {}

// One page, three uses (route data `page`): students, staff (manager and counter staff), the administrator.
describe('SignInPageComponent', () => {
  let harness: RouterTestingHarness;
  let http: HttpTestingController;
  const doc = () => harness.routeNativeElement!.ownerDocument;
  const input = (label: string) => Array.from(doc().querySelectorAll('cc-field'))
    .find(field => field.querySelector('span')!.textContent!.trim() === label)!.querySelector('input') as HTMLInputElement;
  const submit = () => doc().querySelector('button[type="submit"]') as HTMLButtonElement;
  const alert = () => doc().querySelector('[role="alert"]');
  const url = () => TestBed.inject(Router).url;
  const type = (label: string, value: string) => {
    input(label).value = value;
    input(label).dispatchEvent(new Event('input'));
  };
  const fillAndSubmit = async (email = '  ana.pop@student.example ', password = 'correct horse') => {
    type('Email', email);
    type('Password', password);
    harness.detectChanges();
    submit().click();
    await harness.fixture.whenStable();
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([
        { path: 'sign-in', component: SignInPageComponent, data: { page: 'student' } },
        { path: 'staff/sign-in', component: SignInPageComponent, data: { page: 'staff' } },
        { path: 'admin/sign-in', component: SignInPageComponent, data: { page: 'admin' } },
        { path: 'register', component: PageStub },
        { path: 'orders', component: PageStub },
        { path: 'manage', children: [{ path: '', component: PageStub }, { path: 'menus', component: PageStub }] },
        { path: 'counter', component: PageStub },
        { path: 'admin', component: PageStub },
        { path: '', pathMatch: 'full', component: PageStub }
      ], withComponentInputBinding())]
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it.each([
    ['/sign-in', 'Sign in', ['/register', '/staff/sign-in']],
    ['/staff/sign-in', 'Staff sign-in', ['/sign-in', '/admin/sign-in']],
    ['/admin/sign-in', 'Administrator sign-in', ['/sign-in', '/staff/sign-in']]
  ])('given %s, when shown, then its heading is %s and it links to the other pages', async (path, heading, links) => {
    harness = await RouterTestingHarness.create(path);

    expect(doc().querySelector('h1')!.textContent).toContain(heading);
    expect(Array.from(doc().querySelectorAll('nav a')).map(a => a.getAttribute('href'))).toEqual(links);
  });

  it('given an empty field, when shown, then Sign in is disabled', async () => {
    harness = await RouterTestingHarness.create('/sign-in');

    type('Email', 'ana.pop@student.example');
    harness.detectChanges();

    expect(submit().disabled).toBe(true);
  });

  it('given the email and password fields, when shown, then the browser may fill them in', async () => {
    harness = await RouterTestingHarness.create('/sign-in');

    expect(input('Email').getAttribute('autocomplete')).toBe('username');
    expect(input('Email').type).toBe('email');
    expect(input('Password').getAttribute('autocomplete')).toBe('current-password');
    expect(input('Password').type).toBe('password');
  });

  it('given a student, when signing in, then the API gets the trimmed email and the menu opens with the student signed in', async () => {
    harness = await RouterTestingHarness.create('/sign-in');

    await fillAndSubmit();
    const request = http.expectOne('/api/v1/auth/sign-in');
    request.flush(account());
    await harness.fixture.whenStable();

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ email: 'ana.pop@student.example', password: 'correct horse' });
    expect(url()).toBe('/');
    expect(TestBed.inject(SessionStore).account()?.role).toBe('Student');
  });

  it('given a page asked for before signing in, when the student signs in, then it opens', async () => {
    harness = await RouterTestingHarness.create('/sign-in?next=%2Forders');

    await fillAndSubmit();
    http.expectOne('/api/v1/auth/sign-in').flush(account());
    await harness.fixture.whenStable();

    expect(url()).toBe('/orders');
  });

  it('given a page of another area asked for, when the student signs in, then the menu opens instead', async () => {
    harness = await RouterTestingHarness.create('/sign-in?next=%2Fmanage');

    await fillAndSubmit();
    http.expectOne('/api/v1/auth/sign-in').flush(account());
    await harness.fixture.whenStable();

    expect(url()).toBe('/');
  });

  for (const [role, home] of [['Manager', '/manage'], ['CounterStaff', '/counter']] as const) {
    it(`given the staff page, when a ${role} signs in, then ${home} opens`, async () => {
      harness = await RouterTestingHarness.create('/staff/sign-in');

      await fillAndSubmit('staff@canteen.example', 'staff password');
      http.expectOne('/api/v1/auth/sign-in').flush(account({ role }));
      await harness.fixture.whenStable();

      expect(url()).toBe(home);
    });
  }

  it('given the staff page and a manager page asked for, when the manager signs in, then that page opens', async () => {
    harness = await RouterTestingHarness.create('/staff/sign-in?next=%2Fmanage%2Fmenus');

    await fillAndSubmit('manager@canteen.example', 'staff password');
    http.expectOne('/api/v1/auth/sign-in').flush(account({ role: 'Manager' }));
    await harness.fixture.whenStable();

    expect(url()).toBe('/manage/menus');
  });

  it('given the administrator page, when the administrator signs in, then the administration opens', async () => {
    harness = await RouterTestingHarness.create('/admin/sign-in');

    await fillAndSubmit('admin@canteen.example', 'admin password');
    http.expectOne('/api/v1/auth/sign-in').flush(account({ role: 'Administrator' }));
    await harness.fixture.whenStable();

    expect(url()).toBe('/admin');
  });

  const wrongPages: [string, AccountRole, string, string][] = [
    ['/sign-in', 'Manager', 'students', '/staff/sign-in'],
    ['/staff/sign-in', 'Student', 'the canteen manager and counter staff', '/sign-in'],
    ['/staff/sign-in', 'Administrator', 'the canteen manager and counter staff', '/admin/sign-in'],
    ['/admin/sign-in', 'CounterStaff', 'the administrator', '/staff/sign-in']
  ];
  for (const [path, role, who, own] of wrongPages) {
    it(`given ${path}, when a ${role} signs in, then they are signed out again and pointed to ${own}`, async () => {
      harness = await RouterTestingHarness.create(path);

      await fillAndSubmit();
      http.expectOne('/api/v1/auth/sign-in').flush(account({ role }));
      const signOut = http.expectOne('/api/v1/auth/sign-out');
      signOut.flush(null, { status: 204, statusText: 'No Content' });
      await harness.fixture.whenStable();

      expect(signOut.request.method).toBe('POST');
      expect(alert()!.textContent).toContain(`This page is for ${who}.`);
      expect(alert()!.querySelector('a')!.getAttribute('href')).toBe(own);
      expect(url()).toBe(path);
      expect(TestBed.inject(SessionStore).account()).toBeUndefined();
      expect(input('Password').value).toBe('');
    });
  }

  it('given a wrong password, when signing in, then the API message shows, the password is cleared and the page stays', async () => {
    harness = await RouterTestingHarness.create('/sign-in');

    await fillAndSubmit();
    http.expectOne('/api/v1/auth/sign-in').flush(problem('Account.InvalidCredentials', 401).body, problem('Account.InvalidCredentials', 401).init);
    await harness.fixture.whenStable();

    expect(alert()!.textContent).toContain('That email and password do not match an account.');
    expect(input('Password').value).toBe('');
    expect(submit().disabled).toBe(true);
    expect(url()).toBe('/sign-in');
  });

  it('given a request running, when shown, then Sign in is disabled and says it is signing in', async () => {
    harness = await RouterTestingHarness.create('/sign-in');

    await fillAndSubmit();
    harness.detectChanges();

    expect(submit().disabled).toBe(true);
    expect(submit().textContent).toContain('Signing in');
    http.expectOne('/api/v1/auth/sign-in').flush(account());
  });

  it('given the sign-in ended on another page, when shown, then it says so', async () => {
    harness = await RouterTestingHarness.create('/sign-in?reason=ended&next=%2Fticket');

    expect(doc().querySelector('[role="status"]')!.textContent).toContain('Your sign-in has ended.');
  });

  it('given nothing ended, when shown, then no notice shows', async () => {
    harness = await RouterTestingHarness.create('/sign-in');

    expect(doc().querySelector('[role="status"]')).toBeNull();
    expect(alert()).toBeNull();
  });
});
