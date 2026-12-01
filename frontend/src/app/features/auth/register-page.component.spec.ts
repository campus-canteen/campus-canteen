import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { RegisterPageComponent } from './register-page.component';
import { SessionStore } from '../../core/state/session.store';
import { account, problem } from '../../../testing/api-fakes';

@Component({ selector: 'cc-page-stub', template: 'menu' })
class PageStub {}

describe('RegisterPageComponent', () => {
  let harness: RouterTestingHarness;
  let http: HttpTestingController;
  const doc = () => harness.routeNativeElement!.ownerDocument;
  const field = (label: string) => Array.from(doc().querySelectorAll('cc-field'))
    .find(f => f.querySelector('span')!.textContent!.trim() === label)!;
  const input = (label: string) => field(label).querySelector('input') as HTMLInputElement;
  const submit = () => doc().querySelector('button[type="submit"]') as HTMLButtonElement;
  const alert = () => doc().querySelector('[role="alert"]');
  const type = (label: string, value: string) => {
    input(label).value = value;
    input(label).dispatchEvent(new Event('input'));
  };
  const fillAndSubmit = async () => {
    type('Name', ' Ana Pop (SYNTHETIC) ');
    type('Email', ' ana.pop@student.example ');
    type('Password', 'correct horse');
    type('Confirm password', 'correct horse');
    harness.detectChanges();
    submit().click();
    await harness.fixture.whenStable();
  };
  const reveal = (label: string) => field(label).querySelector('button[ccReveal]') as HTMLButtonElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([
        { path: 'register', component: RegisterPageComponent },
        { path: 'sign-in', component: PageStub },
        { path: '', pathMatch: 'full', component: PageStub }
      ])]
    });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create('/register');
  });

  afterEach(() => http.verify());

  it('given the page, when shown, then the fields let the browser suggest a new password and it links to sign in', () => {
    expect(input('Name').getAttribute('autocomplete')).toBe('name');
    expect(input('Email').getAttribute('autocomplete')).toBe('email');
    expect(input('Password').getAttribute('autocomplete')).toBe('new-password');
    expect(input('Confirm password').getAttribute('autocomplete')).toBe('new-password');
    expect(doc().querySelector('a[href="/sign-in"]')!.textContent).toContain('Sign in');
  });

  it('given a field left empty, when shown, then Create account is disabled', () => {
    type('Name', 'Ana');
    type('Email', 'ana.pop@student.example');
    harness.detectChanges();

    expect(submit().disabled).toBe(true);
  });

  it('given the form filled, when creating the account, then it registers, signs in with the same details and opens the menu', async () => {
    await fillAndSubmit();
    const register = http.expectOne('/api/v1/accounts/register');
    register.flush(account(), { status: 201, statusText: 'Created' });
    const signIn = http.expectOne('/api/v1/auth/sign-in');
    signIn.flush(account());
    await harness.fixture.whenStable();

    expect(register.request.method).toBe('POST');
    expect(register.request.body).toEqual({ email: 'ana.pop@student.example', name: 'Ana Pop (SYNTHETIC)', password: 'correct horse' });
    expect(signIn.request.body).toEqual({ email: 'ana.pop@student.example', password: 'correct horse' });
    expect(TestBed.inject(Router).url).toBe('/');
    expect(TestBed.inject(SessionStore).account()?.name).toBe('Ana Pop (SYNTHETIC)');
  });

  it('given a request running, when shown, then the button is disabled and says so', async () => {
    await fillAndSubmit();
    harness.detectChanges();

    expect(submit().disabled).toBe(true);
    expect(submit().textContent).toContain('Creating your account');
    http.expectOne('/api/v1/accounts/register').flush(problem('Account.EmailTaken', 409).body, problem('Account.EmailTaken', 409).init);
  });

  const fieldErrors: [string, number, string, string][] = [
    ['Account.EmailTaken', 409, 'Email', 'An account with this email already exists.'],
    ['Account.EmailInvalid', 400, 'Email', 'Enter an email like name@example.com.'],
    ['Account.NameTooLong', 400, 'Name', 'Account.NameTooLong (detail from the API)'],
    ['Account.PasswordTooShort', 400, 'Password', 'Account.PasswordTooShort (detail from the API)']
  ];
  for (const [code, status, label, message] of fieldErrors) {
    it(`given ${code}, when creating the account, then the message shows under ${label} and nothing signs in`, async () => {
      await fillAndSubmit();
      http.expectOne('/api/v1/accounts/register').flush(problem(code, status).body, problem(code, status).init);
      harness.detectChanges();

      expect(field(label).textContent).toContain(message);
      expect(input(label).getAttribute('aria-invalid')).toBe('true');
      expect(alert()).toBeNull();
      expect(submit().disabled).toBe(false);
      expect(TestBed.inject(Router).url).toBe('/register');
    });
  }

  it('given the API unreachable, when creating the account, then a banner says so', async () => {
    await fillAndSubmit();
    http.expectOne('/api/v1/accounts/register').error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' });
    harness.detectChanges();

    expect(alert()!.textContent).toContain('The canteen server is not reachable');
  });

  it('given both password fields, when shown, then each is hidden with its own Show password button', () => {
    for (const label of ['Password', 'Confirm password']) {
      expect(input(label).type).toBe('password');
      expect(reveal(label).getAttribute('aria-label')).toBe('Show password');
      expect(reveal(label).getAttribute('aria-controls')).toBe(input(label).id);
    }

    reveal('Confirm password').click();
    harness.detectChanges();

    expect(input('Confirm password').type).toBe('text');
    expect(input('Password').type).toBe('password');
  });

  it('given the passwords differ, when creating the account, then the message shows under Confirm password and nothing is sent', async () => {
    type('Name', 'Ana Pop (SYNTHETIC)');
    type('Email', 'ana.pop@student.example');
    type('Password', 'correct horse');
    type('Confirm password', 'correct hose');
    harness.detectChanges();

    submit().click();
    await harness.fixture.whenStable();
    harness.detectChanges();

    http.expectNone('/api/v1/accounts/register');
    expect(field('Confirm password').textContent).toContain('The passwords do not match.');
    expect(input('Confirm password').getAttribute('aria-invalid')).toBe('true');
    expect(input('Password').getAttribute('aria-invalid')).toBeNull();
    expect(alert()).toBeNull();
    expect(submit().disabled).toBe(false);
  });

  it('given Confirm password left empty, when creating the account, then it counts as a mismatch and nothing is sent', async () => {
    type('Name', 'Ana Pop (SYNTHETIC)');
    type('Email', 'ana.pop@student.example');
    type('Password', 'correct horse');
    harness.detectChanges();
    expect(submit().disabled).toBe(false);

    submit().click();
    await harness.fixture.whenStable();
    harness.detectChanges();

    http.expectNone('/api/v1/accounts/register');
    expect(field('Confirm password').textContent).toContain('The passwords do not match.');
  });

  for (const changed of ['Password', 'Confirm password']) {
    it(`given the mismatch shown, when ${changed} changes, then the message goes`, async () => {
      type('Name', 'Ana Pop (SYNTHETIC)');
      type('Email', 'ana.pop@student.example');
      type('Password', 'correct horse');
      type('Confirm password', 'correct hose');
      harness.detectChanges();
      submit().click();
      await harness.fixture.whenStable();
      harness.detectChanges();

      type(changed, 'correct horse!');
      harness.detectChanges();

      expect(field('Confirm password').textContent).not.toContain('The passwords do not match.');
      expect(input('Confirm password').getAttribute('aria-invalid')).toBeNull();
    });
  }

  it('given the hint, when the password has no error, then it says how long a password must be', () => {
    expect(field('Password').textContent).toContain('8 characters or more.');
  });
});
