import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ForgotPasswordPageComponent } from './forgot-password-page.component';
import { useLanguage } from '../../core/state/language.store';
import { REMEMBER_PASSWORD } from '../../shared/ui/passwords';
import { problem } from '../../../testing/api-fakes';

@Component({ selector: 'cc-page-stub', template: 'sign in' })
class PageStubComponent {}

const SEND = '/api/v1/accounts/password/reset/code';
const RESET = '/api/v1/accounts/password/reset';

describe('ForgotPasswordPageComponent', () => {
  let harness: RouterTestingHarness;
  let http: HttpTestingController;
  let remembered: [string, string][];
  const doc = () => harness.routeNativeElement!.ownerDocument;
  const field = (label: string) => Array.from(doc().querySelectorAll('cc-field'))
    .find(f => f.querySelector('span')!.textContent!.trim() === label)!;
  const input = (label: string) => field(label).querySelector('input') as HTMLInputElement;
  const message = (label: string) => field(label).querySelector('p')?.textContent?.trim() ?? '';
  const submit = () => doc().querySelector('button[type="submit"]') as HTMLButtonElement;
  const button = (name: string) => Array.from(doc().querySelectorAll('button')).find(b => b.textContent!.trim() === name) as HTMLButtonElement;
  const heading = () => doc().querySelector('h1')!.textContent!.trim();
  const alert = () => doc().querySelector('[role="alert"]')?.textContent ?? '';
  const status = () => doc().querySelector('[role="status"]')?.textContent ?? '';
  const type = (label: string, value: string) => {
    input(label).value = value;
    input(label).dispatchEvent(new Event('input'));
  };
  const settle = async () => {
    await harness.fixture.whenStable();
    harness.detectChanges();
  };
  const accepted = () => http.expectOne(SEND).flush(null, { status: 202, statusText: 'Accepted' });
  const refuse = (url: string, code: string, status: number) => http.expectOne(url).flush(problem(code, status).body, problem(code, status).init);
  const sendEmail = async (email = ' ana.pop@info.uaic.ro ') => {
    type('Email', email);
    harness.detectChanges();
    submit().click();
    await harness.fixture.whenStable();
  };
  const toCodeStep = async () => {
    await sendEmail();
    accepted();
    await settle();
  };
  const fillReset = async (code = ' 123456 ', password = 'new horse staple', confirm = password) => {
    type('Code', code);
    type('New password', password);
    type('Confirm password', confirm);
    harness.detectChanges();
    submit().click();
    await harness.fixture.whenStable();
  };

  beforeEach(async () => {
    remembered = [];
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: REMEMBER_PASSWORD, useValue: (email: string, password: string) => remembered.push([email, password]) }, provideRouter([
        { path: 'forgot-password', component: ForgotPasswordPageComponent },
        { path: 'sign-in', component: PageStubComponent }
      ])]
    });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create('/forgot-password');
  });

  afterEach(() => {
    useLanguage('en');
    http.verify();
  });

  it('given the page, when shown, then it asks for the email, says staff ask the administrator and links to sign in', () => {
    expect(heading()).toBe('Forgot your password?');
    expect(doc().body.textContent).toContain('Canteen staff ask the administrator instead.');
    expect(input('Email').getAttribute('autocomplete')).toBe('email');
    expect(submit().disabled).toBe(true);
    expect(doc().querySelector('a[href="/sign-in"]')!.textContent).toBe('Sign in');
  });

  it('given an email, when sent, then it POSTs it trimmed in the page’s language and the code step says a code is on its way if the account exists', async () => {
    useLanguage('fr');

    await sendEmail();
    expect(submit().disabled).toBe(true);
    const request = http.expectOne(SEND);
    request.flush(null, { status: 202, statusText: 'Accepted' });
    await settle();

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ email: 'ana.pop@info.uaic.ro', language: 'fr' });
    expect(heading()).toBe('Check your email');
    expect(doc().querySelector('[data-sent-to]')!.textContent).toContain('If ana.pop@info.uaic.ro has a student account, a 6-digit code is on its way to it.');
    expect(doc().querySelector('[data-spam-hint]')!.textContent).toContain('Not there after a minute?');
  });

  it('given the code step, when shown, then password managers see the email as the username, the code and a new password', async () => {
    await toCodeStep();

    const username = doc().querySelector('input[autocomplete="username"]') as HTMLInputElement;
    expect(username.value).toBe('ana.pop@info.uaic.ro');
    expect(username.hidden).toBe(true);
    expect(input('Code').getAttribute('autocomplete')).toBe('one-time-code');
    expect(input('New password').getAttribute('autocomplete')).toBe('new-password');
    expect(input('Confirm password').getAttribute('autocomplete')).toBe('new-password');
    expect(submit().disabled).toBe(true);
  });

  it('given the email sent, when the code step replaces it, then the step’s heading takes the focus', async () => {
    const atStart = doc().activeElement;

    await toCodeStep();

    expect(atStart).toBe(doc().body);
    expect(heading()).toBe('Check your email');
    expect(doc().activeElement).toBe(doc().querySelector('h1'));
  });

  it('given an email of the wrong shape, when refused, then the message shows under Email', async () => {
    await sendEmail('ana');

    refuse(SEND, 'Account.EmailInvalid', 400);
    await settle();

    expect(heading()).toBe('Forgot your password?');
    expect(message('Email')).toBe('Enter an email like name@example.com.');
  });

  it('given the server unreachable, when sending the email, then the banner says so', async () => {
    await sendEmail();

    http.expectOne(SEND).error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' });
    await settle();

    expect(alert()).toContain('The canteen server is not reachable');
  });

  it('given the code and a new password, when set, then it POSTs them without the confirmation and opens sign-in with reason=reset', async () => {
    await toCodeStep();

    await fillReset();
    const request = http.expectOne(RESET);
    request.flush(null, { status: 204, statusText: 'No Content' });
    await settle();

    expect(request.request.body).toEqual({ email: 'ana.pop@info.uaic.ro', code: '123456', newPassword: 'new horse staple' });
    expect(TestBed.inject(Router).url).toBe('/sign-in?reason=reset');
    expect(remembered).toEqual([['ana.pop@info.uaic.ro', 'new horse staple']]);
  });

  it('given a confirmation that differs, when set, then nothing is sent and the mismatch shows under Confirm password until a password changes', async () => {
    await toCodeStep();

    await fillReset(' 123456 ', 'new horse staple', 'new horse stapel');
    harness.detectChanges();

    expect(message('Confirm password')).toBe('The passwords do not match.');
    type('New password', 'new horse stapel');
    harness.detectChanges();
    expect(message('Confirm password')).toBe('');
  });

  it('given a wrong code (or an email with no student account), when refused, then the message under Code names both', async () => {
    await toCodeStep();
    await fillReset();

    refuse(RESET, 'Account.CodeWrong', 422);
    await settle();

    expect(message('Code')).toBe('That code does not work for this email. Check the email and the newest code from CampusCanteen.');
    expect(TestBed.inject(Router).url).toBe('/forgot-password');
    expect(remembered).toEqual([]);
  });

  it('given an expired code, when refused, then the app’s message shows under Code', async () => {
    await toCodeStep();
    await fillReset();

    refuse(RESET, 'Account.CodeExpired', 422);
    await settle();

    expect(message('Code')).toBe('This code has expired. Send a new code.');
  });

  it('given a short new password, when refused, then the API’s words show under New password', async () => {
    await toCodeStep();
    await fillReset(' 123456 ', 'short');

    http.expectOne(RESET).flush(
      { code: 'Account.PasswordTooShort', detail: 'Password must have at least 8 characters.' },
      { status: 400, statusText: 'Bad Request' });
    await settle();

    expect(message('New password')).toBe('Password must have at least 8 characters.');
  });

  it('given an email refused at the reset, when it fails, then the banner says so, since this step shows no Email field', async () => {
    await toCodeStep();
    await fillReset();

    refuse(RESET, 'Account.EmailInvalid', 400);
    await settle();

    expect(alert()).toContain('Enter an email like name@example.com.');
  });

  it('given a refusal without a code, when setting the password, then the fallback says it was not set', async () => {
    await toCodeStep();
    await fillReset();

    http.expectOne(RESET).flush(null, { status: 500, statusText: 'Server Error' });
    await settle();

    expect(alert()).toContain('The password could not be set. Try again.');
  });

  it('given the code step, when sending a new code, then it asks again for the same email and says only the newest works', async () => {
    await toCodeStep();

    button('Send a new code').click();
    const request = http.expectOne(SEND);
    request.flush(null, { status: 202, statusText: 'Accepted' });
    await settle();

    expect(request.request.body).toEqual({ email: 'ana.pop@info.uaic.ro', language: 'en' });
    expect(status()).toContain('Only the newest code works.');
  });

  it('given the code step, when Change email is pressed, then the email step returns with the email as typed', async () => {
    await toCodeStep();

    button('Change email').click();
    await settle();

    expect(heading()).toBe('Forgot your password?');
    // jsdom's email input drops the spaces typed around it.
    expect(input('Email').value).toBe('ana.pop@info.uaic.ro');
  });
});
