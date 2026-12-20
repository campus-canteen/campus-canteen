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
class PageStubComponent {}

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
  /** `code` only on the administrator's page, the one page with that field. */
  const fillAndSubmit = async (email = '  ana.pop@student.example ', password = 'correct horse', code?: string) => {
    type('Email', email);
    type('Password', password);
    if (code !== undefined) type('Authenticator code', code);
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
        { path: 'register', component: PageStubComponent },
        { path: 'forgot-password', component: PageStubComponent },
        { path: 'orders', component: PageStubComponent },
        { path: 'manage', children: [{ path: '', component: PageStubComponent }, { path: 'menus', component: PageStubComponent }] },
        { path: 'counter', component: PageStubComponent },
        { path: 'admin', component: PageStubComponent },
        { path: '', pathMatch: 'full', component: PageStubComponent }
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

  it.each(['/sign-in', '/staff/sign-in', '/admin/sign-in'])('given %s, when shown, then it offers the three languages (D57)', async path => {
    harness = await RouterTestingHarness.create(path);

    const languages = doc().querySelector('[role="group"][aria-label="Language"]')!;
    expect(Array.from(languages.querySelectorAll('button')).map(b => b.textContent!.trim())).toEqual(['Română', 'English', 'Français']);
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

  it.each(['/sign-in', '/staff/sign-in', '/admin/sign-in'])('given %s, when Show password is pressed, then the password shows and it says Hide password', async path => {
    harness = await RouterTestingHarness.create(path);
    const reveal = doc().querySelector('button[aria-controls="' + input('Password').id + '"]') as HTMLButtonElement;
    expect(reveal.getAttribute('aria-label')).toBe('Show password');

    reveal.click();
    harness.detectChanges();

    expect(input('Password').type).toBe('text');
    expect(reveal.getAttribute('aria-label')).toBe('Hide password');
    expect(reveal.getAttribute('aria-pressed')).toBe('true');
  });

  it('given the administrator page, when shown, then the code is hidden like the password and its own button shows it', async () => {
    harness = await RouterTestingHarness.create('/admin/sign-in');
    const code = input('Authenticator code');
    const reveal = doc().querySelector('button[aria-controls="' + code.id + '"]') as HTMLButtonElement;
    expect(code.type).toBe('password');
    expect(reveal.getAttribute('aria-label')).toBe('Show code');

    reveal.click();
    harness.detectChanges();

    expect(code.type).toBe('text');
    expect(input('Password').type).toBe('password');
    expect(reveal.getAttribute('aria-label')).toBe('Hide code');
  });

  it('given the password shown, when signing in is refused, then it is hidden again', async () => {
    harness = await RouterTestingHarness.create('/sign-in');
    (doc().querySelector('button[aria-label="Show password"]') as HTMLButtonElement).click();
    harness.detectChanges();

    await fillAndSubmit();
    http.expectOne('/api/v1/auth/sign-in').flush(problem('Account.InvalidCredentials', 401).body, problem('Account.InvalidCredentials', 401).init);
    await harness.fixture.whenStable();

    expect(input('Password').type).toBe('password');
    expect(doc().querySelector('button[aria-label="Show password"]')).not.toBeNull();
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

  it('given the administrator page, when the administrator signs in with the code, then the API gets it and the administration opens', async () => {
    harness = await RouterTestingHarness.create('/admin/sign-in');

    await fillAndSubmit('admin@canteen.example', 'admin password', ' 287082 ');
    const request = http.expectOne('/api/v1/auth/sign-in');
    request.flush(account({ role: 'Administrator' }));
    await harness.fixture.whenStable();

    expect(request.request.body).toEqual({ email: 'admin@canteen.example', password: 'admin password', code: '287082' });
    expect(url()).toBe('/admin');
  });

  it('given the administrator page without a code, when shown, then Sign in is disabled and the field says what to type', async () => {
    harness = await RouterTestingHarness.create('/admin/sign-in');

    type('Email', 'admin@canteen.example');
    type('Password', 'admin password');
    harness.detectChanges();

    expect(submit().disabled).toBe(true);
    expect(input('Authenticator code').getAttribute('autocomplete')).toBe('one-time-code');
    expect(input('Authenticator code').getAttribute('inputmode')).toBe('numeric');
  });

  it.each(['/sign-in', '/staff/sign-in'])('given %s, when shown, then it has no code field and sends no code', async path => {
    harness = await RouterTestingHarness.create(path);

    await fillAndSubmit('ana@student.example', 'correct horse');
    const request = http.expectOne('/api/v1/auth/sign-in');
    request.flush(account({ role: path === '/sign-in' ? 'Student' : 'Manager' }));
    await harness.fixture.whenStable();

    expect(doc().querySelector('input[name="code"]')).toBeNull();
    expect(request.request.body).toEqual({ email: 'ana@student.example', password: 'correct horse' });
  });

  it('given the administrator page, when the code is wrong, then the message asks for the code of now and both secrets are cleared', async () => {
    harness = await RouterTestingHarness.create('/admin/sign-in');

    await fillAndSubmit('admin@canteen.example', 'admin password', '000000');
    http.expectOne('/api/v1/auth/sign-in').flush(problem('Account.CodeRequired', 401).body, problem('Account.CodeRequired', 401).init);
    await harness.fixture.whenStable();

    expect(alert()!.textContent).toContain('Enter the 6-digit code your authenticator app shows now.');
    expect(alert()!.querySelector('a')).toBeNull();
    expect(input('Password').value).toBe('');
    expect(input('Authenticator code').value).toBe('');
    expect(url()).toBe('/admin/sign-in');
  });

  it('given the student page, when the email is locked (R30), then the message says how long and links to a new password', async () => {
    harness = await RouterTestingHarness.create('/sign-in');

    await fillAndSubmit();
    const locked = problem('Account.TooManySignIns', 429, 'Too many wrong sign-ins. Try again in 15 min.');
    http.expectOne('/api/v1/auth/sign-in').flush(locked.body, locked.init);
    await harness.fixture.whenStable();

    expect(alert()!.textContent).toContain('Too many wrong sign-ins. Try again in 15 minutes.');
    const link = alert()!.querySelector('a')!;
    expect(link.textContent).toContain('Set a new password to sign in now');
    expect(link.getAttribute('href')).toBe('/forgot-password');
    expect(input('Password').value).toBe('');
  });

  it('given a locked email, when the next attempt gives another answer, then the link to a new password goes', async () => {
    harness = await RouterTestingHarness.create('/sign-in');
    const locked = problem('Account.TooManySignIns', 429, 'Too many wrong sign-ins. Try again in 3 min.');
    await fillAndSubmit();
    http.expectOne('/api/v1/auth/sign-in').flush(locked.body, locked.init);
    await harness.fixture.whenStable();

    await fillAndSubmit();
    http.expectOne('/api/v1/auth/sign-in').flush(problem('Account.InvalidCredentials', 401).body, problem('Account.InvalidCredentials', 401).init);
    await harness.fixture.whenStable();

    expect(alert()!.textContent).toContain('That email and password do not match an account.');
    expect(alert()!.querySelector('a')).toBeNull();
  });

  it.each([
    ['/staff/sign-in', 'manager@canteen.example', undefined],
    ['/admin/sign-in', 'admin@canteen.example', '123456']
  ])('given %s, when the email is locked (R30), then the message says how long with no link (staff have no emailed reset)', async (path, email, code) => {
    harness = await RouterTestingHarness.create(path);

    await fillAndSubmit(email, 'a password', code);
    const locked = problem('Account.TooManySignIns', 429, 'Too many wrong sign-ins. Try again in 15 min.');
    http.expectOne('/api/v1/auth/sign-in').flush(locked.body, locked.init);
    await harness.fixture.whenStable();

    expect(alert()!.textContent).toContain('Try again in 15 minutes.');
    expect(alert()!.querySelector('a')).toBeNull();
  });

  it.each([
    ['/sign-in', 'students'],
    ['/staff/sign-in', 'the canteen manager and counter staff']
  ])('given %s, when the administrator signs in (the API asks for its code), then it is pointed to the administrator page', async (path, who) => {
    harness = await RouterTestingHarness.create(path);

    await fillAndSubmit('admin@canteen.example', 'admin password');
    http.expectOne('/api/v1/auth/sign-in').flush(problem('Account.CodeRequired', 401).body, problem('Account.CodeRequired', 401).init);
    await harness.fixture.whenStable();

    expect(alert()!.textContent).toContain(`This page is for ${who}.`);
    expect(alert()!.querySelector('a')!.getAttribute('href')).toBe('/admin/sign-in');
    expect(url()).toBe(path);
  });

  // The administrator never reaches this on another page: the API asks for its code first (tested above).
  const wrongPages: [string, AccountRole, string, string, string | undefined][] = [
    ['/sign-in', 'Manager', 'students', '/staff/sign-in', undefined],
    ['/staff/sign-in', 'Student', 'the canteen manager and counter staff', '/sign-in', undefined],
    ['/admin/sign-in', 'CounterStaff', 'the administrator', '/staff/sign-in', '123456']
  ];
  for (const [path, role, who, own, code] of wrongPages) {
    it(`given ${path}, when a ${role} signs in, then they are signed out again and pointed to ${own}`, async () => {
      harness = await RouterTestingHarness.create(path);

      await fillAndSubmit(undefined, undefined, code);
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

  it('given the register page made the account but could not sign in, when shown, then it says the account was created', async () => {
    harness = await RouterTestingHarness.create('/sign-in?reason=created');

    expect(doc().querySelector('[role="status"]')!.textContent).toContain('Your account was created. Sign in with your email and password.');
  });

  it('given the student deleted their account (R37), when shown, then it says so and that the orders stay without a name', async () => {
    harness = await RouterTestingHarness.create('/sign-in?reason=deleted');

    expect(doc().querySelector('[role="status"]')!.textContent).toContain('Your account is deleted. Your orders stay in the canteen’s records without your name.');
  });

  it.each(['/sign-in', '/staff/sign-in'])('given %s after Sign out everywhere (R44), when shown, then it says every device is signed out', async path => {
    harness = await RouterTestingHarness.create(`${path}?reason=everywhere`);

    expect(doc().querySelector('[role="status"]')!.textContent).toContain('You are signed out on every device. Sign in again to continue here.');
  });

  it('given the forgot password page set a new password, when shown, then it says to sign in with the new one', async () => {
    harness = await RouterTestingHarness.create('/sign-in?reason=reset');

    expect(doc().querySelector('[role="status"]')!.textContent).toContain('Your password is changed. Sign in with the new one.');
  });

  it.each([
    ['/sign-in', 1],
    ['/staff/sign-in', 0],
    ['/admin/sign-in', 0]
  ])('given %s, when shown, then it has %i link to Forgot your password? (students only, R25)', async (path, count) => {
    harness = await RouterTestingHarness.create(path);

    const links = Array.from(doc().querySelectorAll('a[href="/forgot-password"]'));
    expect(links.length).toBe(count);
    expect(links.map(a => a.textContent!.trim())).toEqual(count ? ['Forgot your password?'] : []);
  });

  it('given nothing ended, when shown, then no notice shows', async () => {
    harness = await RouterTestingHarness.create('/sign-in');

    expect(doc().querySelector('[role="status"]')).toBeNull();
    expect(alert()).toBeNull();
  });
});
