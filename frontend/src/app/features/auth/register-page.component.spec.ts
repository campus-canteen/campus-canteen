import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { RegisterPageComponent } from './register-page.component';
import { SessionStore } from '../../core/state/session.store';
import { useLanguage } from '../../core/state/language.store';
import { account, problem } from '../../../testing/api-fakes';
import { RegistrationCodeSent } from '../../core/models/api.models';

@Component({ selector: 'cc-page-stub', template: 'menu' })
class PageStubComponent {}

const SEND = '/api/v1/accounts/register/code';
const VERIFY = '/api/v1/accounts/register/verify';
const sent = (email = 'ana.pop@info.uaic.ro'): RegistrationCodeSent =>
  ({ email, expiresAt: '2026-11-02T07:45:00Z', resendAt: '2026-11-02T07:31:00Z' });

describe('RegisterPageComponent', () => {
  let harness: RouterTestingHarness;
  let http: HttpTestingController;
  const doc = () => harness.routeNativeElement!.ownerDocument;
  const field = (label: string) => Array.from(doc().querySelectorAll('cc-field'))
    .find(f => f.querySelector('span')!.textContent!.trim() === label)!;
  const input = (label: string) => field(label).querySelector('input') as HTMLInputElement;
  const submit = () => doc().querySelector('button[type="submit"]') as HTMLButtonElement;
  const button = (name: string) => Array.from(doc().querySelectorAll('button')).find(b => b.textContent!.trim() === name) as HTMLButtonElement;
  const heading = () => doc().querySelector('h1')!.textContent!.trim();
  const alert = () => doc().querySelector('[role="alert"]');
  const status = () => doc().querySelector('[role="status"]');
  const type = (label: string, value: string) => {
    input(label).value = value;
    input(label).dispatchEvent(new Event('input'));
  };
  const settle = async () => {
    await harness.fixture.whenStable();
    harness.detectChanges();
  };
  const fillAndSubmit = async () => {
    type('Name', ' Ana Pop (SYNTHETIC) ');
    type('Email', ' Ana.Pop@info.uaic.ro ');
    type('Password', 'correct horse');
    type('Confirm password', 'correct horse');
    harness.detectChanges();
    submit().click();
    await harness.fixture.whenStable();
  };
  /** Step 1 answered: the page asks for the code. */
  const toCodeStep = async () => {
    await fillAndSubmit();
    http.expectOne(SEND).flush(sent(), { status: 202, statusText: 'Accepted' });
    await settle();
  };
  const enterCode = async (code: string) => {
    type('Code', code);
    harness.detectChanges();
    submit().click();
    await harness.fixture.whenStable();
  };
  const refuse = (url: string, code: string, status: number) => http.expectOne(url).flush(problem(code, status).body, problem(code, status).init);
  const reveal = (label: string) => field(label).querySelector('button[ccReveal]') as HTMLButtonElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([
        { path: 'register', component: RegisterPageComponent },
        { path: 'sign-in', component: PageStubComponent },
        { path: '', pathMatch: 'full', component: PageStubComponent }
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

  it('given the page, when shown, then the email asks for a university one without naming a domain the API sets', () => {
    expect(field('Email').textContent).toContain('Your university email. We send a code to it.');
    expect(doc().body.textContent).not.toContain('uaic');
  });

  it('given a field left empty, when shown, then Send code is disabled', () => {
    type('Name', 'Ana');
    type('Email', 'ana.pop@info.uaic.ro');
    harness.detectChanges();

    expect(submit().disabled).toBe(true);
  });

  it('given the app in Romanian, when sending the code, then it asks for the email in Romanian (D57)', async () => {
    useLanguage('ro');
    try {
      await fillAndSubmit();
      const request = http.expectOne(SEND);

      expect(request.request.body.language).toBe('ro');
      request.flush(sent(), { status: 202, statusText: 'Accepted' });
    } finally {
      useLanguage('en');
    }
  });

  it('given the form filled, when sending the code, then it POSTs the trimmed details and asks for the code sent to the API\'s address', async () => {
    await fillAndSubmit();
    const request = http.expectOne(SEND);
    request.flush(sent(), { status: 202, statusText: 'Accepted' });
    await settle();

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ email: 'Ana.Pop@info.uaic.ro', name: 'Ana Pop (SYNTHETIC)', password: 'correct horse', language: 'en' });
    expect(heading()).toBe('Check your email');
    expect(doc().querySelector('[data-sent-to]')!.textContent).toContain('ana.pop@info.uaic.ro');
    expect(doc().querySelector('[data-spam-hint]')!.textContent).toContain('spam or junk folder');
    expect(input('Code').getAttribute('autocomplete')).toBe('one-time-code');
    expect(input('Code').getAttribute('inputmode')).toBe('numeric');
    expect(status()).toBeNull();
    expect(TestBed.inject(Router).url).toBe('/register');
  });

  it('given the page just opened, when shown, then its heading has not taken the focus', () => {
    expect(doc().activeElement).toBe(doc().body);
  });

  it('given the code sent, when the code step replaces the details, then its heading takes the focus, and the details’ heading on Change details', async () => {
    await toCodeStep();
    const atCode = [heading(), doc().activeElement === doc().querySelector('h1')];
    button('Change details').focus();

    button('Change details').click();
    await settle();

    expect(atCode).toEqual(['Check your email', true]);
    expect(heading()).toBe('Create an account');
    expect(doc().activeElement).toBe(doc().querySelector('h1'));
    expect(doc().querySelector('h1')!.getAttribute('tabindex')).toBe('-1');
  });

  it('given a code request running, when shown, then the button is disabled and says so', async () => {
    await fillAndSubmit();
    harness.detectChanges();

    expect(submit().disabled).toBe(true);
    expect(submit().textContent).toContain('Sending the code');
    refuse(SEND, 'Account.EmailTaken', 409);
  });

  const detailsErrors: [string, number, string, string][] = [
    ['Account.EmailTaken', 409, 'Email', 'An account with this email already exists.'],
    ['Account.EmailInvalid', 400, 'Email', 'Enter an email like name@example.com.'],
    ['Account.EmailDomainNotAllowed', 400, 'Email', 'Account.EmailDomainNotAllowed (detail from the API)'],
    ['Account.NameTooLong', 400, 'Name', 'Account.NameTooLong (detail from the API)'],
    ['Account.PasswordTooShort', 400, 'Password', 'Account.PasswordTooShort (detail from the API)']
  ];
  for (const [code, status, label, message] of detailsErrors) {
    it(`given ${code}, when sending the code, then the message shows under ${label} and the details stay`, async () => {
      await fillAndSubmit();
      refuse(SEND, code, status);
      await settle();

      expect(field(label).textContent).toContain(message);
      expect(input(label).getAttribute('aria-invalid')).toBe('true');
      expect(alert()).toBeNull();
      expect(heading()).toBe('Create an account');
      expect(submit().disabled).toBe(false);
    });
  }

  const detailsBanners: [string, number, string][] = [
    ['Account.CodeResendTooSoon', 429, 'Account.CodeResendTooSoon (detail from the API)'],
    ['Email.SendFailed', 503, 'The email with your code could not be sent just now.']
  ];
  for (const [code, status, message] of detailsBanners) {
    it(`given ${code}, when sending the code, then a banner says so on the details`, async () => {
      await fillAndSubmit();
      refuse(SEND, code, status);
      await settle();

      expect(alert()!.textContent).toContain(message);
      expect(heading()).toBe('Create an account');
    });
  }

  it('given the API unreachable, when sending the code, then a banner says so', async () => {
    await fillAndSubmit();
    http.expectOne(SEND).error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' });
    await settle();

    expect(alert()!.textContent).toContain('The canteen server is not reachable');
  });

  it('given the code step, when entering the right code, then it verifies, signs in with the kept password and opens the menu', async () => {
    await toCodeStep();

    await enterCode(' 123456 ');
    const verify = http.expectOne(VERIFY);
    verify.flush(account(), { status: 201, statusText: 'Created' });
    const signIn = http.expectOne('/api/v1/auth/sign-in');
    signIn.flush(account());
    await harness.fixture.whenStable();

    expect(verify.request.body).toEqual({ email: 'ana.pop@info.uaic.ro', code: '123456' });
    expect(signIn.request.body).toEqual({ email: 'ana.pop@info.uaic.ro', password: 'correct horse' });
    expect(TestBed.inject(Router).url).toBe('/');
    expect(TestBed.inject(SessionStore).account()?.name).toBe('Ana Pop (SYNTHETIC)');
  });

  it('given the code verified, when the sign-in after it fails, then the sign-in page opens saying the account was created', async () => {
    await toCodeStep();

    await enterCode('123456');
    http.expectOne(VERIFY).flush(account(), { status: 201, statusText: 'Created' });
    refuse('/api/v1/auth/sign-in', 'Server.Error', 500);
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/sign-in?reason=created');
    expect(TestBed.inject(SessionStore).account()).toBeUndefined();
  });

  it('given the code step, when no code is typed, then Create account is disabled', async () => {
    await toCodeStep();

    expect(submit().textContent).toContain('Create account');
    expect(submit().disabled).toBe(true);
  });

  it('given a code being checked, when shown, then every button is disabled and Create account says so', async () => {
    await toCodeStep();
    await enterCode('123456');
    harness.detectChanges();

    expect(submit().textContent).toContain('Creating your account');
    expect(submit().disabled).toBe(true);
    expect(button('Send a new code').disabled).toBe(true);
    expect(button('Change details').disabled).toBe(true);
    refuse(VERIFY, 'Account.CodeWrong', 422);
  });

  const codeErrors: [string, number, string][] = [
    ['Account.CodeWrong', 422, 'That code is not right.'],
    ['Account.CodeExpired', 422, 'This code has expired. Send a new code.'],
    ['Account.CodeAttemptsExceeded', 422, 'Too many wrong codes']
  ];
  for (const [code, status, message] of codeErrors) {
    it(`given ${code}, when entering the code, then the message shows under Code and nothing signs in`, async () => {
      await toCodeStep();

      await enterCode('654321');
      refuse(VERIFY, code, status);
      await settle();

      expect(field('Code').textContent).toContain(message);
      expect(input('Code').getAttribute('aria-invalid')).toBe('true');
      expect(alert()).toBeNull();
      expect(heading()).toBe('Check your email');
      expect(TestBed.inject(Router).url).toBe('/register');
    });
  }

  it('given an account made meanwhile for the email, when entering the code, then a banner says so on the code step', async () => {
    await toCodeStep();

    await enterCode('123456');
    refuse(VERIFY, 'Account.EmailTaken', 409);
    await settle();

    expect(alert()!.textContent).toContain('An account with this email already exists.');
    expect(heading()).toBe('Check your email');
  });

  it('given the sign-up no longer kept, when entering the code, then the details come back with the banner', async () => {
    await toCodeStep();

    await enterCode('123456');
    refuse(VERIFY, 'Account.RegistrationNotFound', 404);
    await settle();

    expect(heading()).toBe('Create an account');
    expect(alert()!.textContent).toContain('There is no sign-up waiting for this email any more.');
    expect(input('Name').value).toBe(' Ana Pop (SYNTHETIC) ');
  });

  it('given the code step, when sending a new code, then it POSTs the same details and says a new one is on its way', async () => {
    await toCodeStep();
    type('Code', '111111');
    harness.detectChanges();

    button('Send a new code').click();
    const request = http.expectOne(SEND);
    request.flush(sent(), { status: 202, statusText: 'Accepted' });
    await settle();

    expect(request.request.body).toEqual({ email: 'Ana.Pop@info.uaic.ro', name: 'Ana Pop (SYNTHETIC)', password: 'correct horse', language: 'en' });
    expect(status()!.textContent).toContain('A new code is on its way.');
    expect(input('Code').value).toBe('');
  });

  it('given a new code asked too soon, when sending it, then the API\'s wait shows in the banner, not under Code, and the notice goes', async () => {
    await toCodeStep();
    button('Send a new code').click();
    http.expectOne(SEND).flush(sent(), { status: 202, statusText: 'Accepted' });
    await settle();

    button('Send a new code').click();
    refuse(SEND, 'Account.CodeResendTooSoon', 429);
    await settle();

    expect(alert()!.textContent).toContain('Account.CodeResendTooSoon (detail from the API)');
    expect(input('Code').getAttribute('aria-invalid')).toBeNull();
    expect(status()).toBeNull();
  });

  it('given the code step, when changing the details, then the form comes back as typed and nothing is sent', async () => {
    await toCodeStep();

    button('Change details').click();
    await settle();

    expect(heading()).toBe('Create an account');
    expect(input('Email').value).toBe('Ana.Pop@info.uaic.ro');
    expect(submit().textContent).toContain('Send code');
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

  it('given the passwords differ, when sending the code, then the message shows under Confirm password and nothing is sent', async () => {
    type('Name', 'Ana Pop (SYNTHETIC)');
    type('Email', 'ana.pop@info.uaic.ro');
    type('Password', 'correct horse');
    type('Confirm password', 'correct hose');
    harness.detectChanges();

    submit().click();
    await settle();

    http.expectNone(SEND);
    expect(field('Confirm password').textContent).toContain('The passwords do not match.');
    expect(input('Confirm password').getAttribute('aria-invalid')).toBe('true');
    expect(input('Password').getAttribute('aria-invalid')).toBeNull();
    expect(alert()).toBeNull();
    expect(submit().disabled).toBe(false);
  });

  it('given Confirm password left empty, when sending the code, then it counts as a mismatch and nothing is sent', async () => {
    type('Name', 'Ana Pop (SYNTHETIC)');
    type('Email', 'ana.pop@info.uaic.ro');
    type('Password', 'correct horse');
    harness.detectChanges();
    expect(submit().disabled).toBe(false);

    submit().click();
    await settle();

    http.expectNone(SEND);
    expect(field('Confirm password').textContent).toContain('The passwords do not match.');
  });

  for (const changed of ['Password', 'Confirm password']) {
    it(`given the mismatch shown, when ${changed} changes, then the message goes`, async () => {
      type('Name', 'Ana Pop (SYNTHETIC)');
      type('Email', 'ana.pop@info.uaic.ro');
      type('Password', 'correct horse');
      type('Confirm password', 'correct hose');
      harness.detectChanges();
      submit().click();
      await settle();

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
