import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ChangePasswordComponent } from './change-password.component';
import { SessionStore } from '../../core/state/session.store';
import { REMEMBER_PASSWORD } from '../../shared/ui/passwords';
import { account, problem } from '../../../testing/api-fakes';

const CHANGE = '/api/v1/me/password';

describe('ChangePasswordComponent', () => {
  let fixture: ComponentFixture<ChangePasswordComponent>;
  let http: HttpTestingController;
  let changes: number;
  let remembered: [string, string][];
  const page = () => fixture.nativeElement as HTMLElement;
  const field = (label: string) => Array.from(page().querySelectorAll('cc-field'))
    .find(f => f.querySelector('span')!.textContent!.trim() === label)!;
  const input = (label: string) => field(label).querySelector('input') as HTMLInputElement;
  const message = (label: string) => field(label).querySelector('p')?.textContent?.trim() ?? '';
  const submit = () => page().querySelector('button[type="submit"]') as HTMLButtonElement;
  const type = (label: string, value: string) => {
    input(label).value = value;
    input(label).dispatchEvent(new Event('input'));
  };
  const fill = async (current: string, next: string, confirm = next) => {
    type('Current password', current);
    type('New password', next);
    type('Confirm password', confirm);
    fixture.detectChanges();
    submit().click();
    await fixture.whenStable();
  };
  const refuse = (code: string, status: number) => http.expectOne(CHANGE).flush(problem(code, status).body, problem(code, status).init);

  beforeEach(() => {
    remembered = [];
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: REMEMBER_PASSWORD, useValue: (email: string, password: string) => remembered.push([email, password]) }]
    });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(SessionStore).signedIn(account({ email: 'maria@canteen.example' }));
    fixture = TestBed.createComponent(ChangePasswordComponent);
    changes = 0;
    fixture.componentInstance.changed.subscribe(() => changes++);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given the form, when shown, then password managers see the account, the current password and a new one', () => {
    const username = page().querySelector('input[autocomplete="username"]') as HTMLInputElement;
    expect(username.value).toBe('maria@canteen.example');
    expect(username.hidden).toBe(true);
    expect(username.readOnly).toBe(true);
    expect(input('Current password').getAttribute('autocomplete')).toBe('current-password');
    expect(input('New password').getAttribute('autocomplete')).toBe('new-password');
    expect(input('Confirm password').getAttribute('autocomplete')).toBe('new-password');
  });

  it('given an empty form, when shown, then Change password is disabled', () => {
    expect(submit().disabled).toBe(true);
  });

  it('given both passwords, when sent, then it PUTs them, without the confirmation or the username, and says other devices are signed out', async () => {
    await fill('correct horse', 'new horse staple');
    expect(submit().disabled).toBe(true);
    const request = http.expectOne(CHANGE);

    request.flush(null, { status: 204, statusText: 'No Content' });
    await fixture.whenStable();

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ currentPassword: 'correct horse', newPassword: 'new horse staple' });
    expect(page().querySelector('[role="status"]')!.textContent).toContain('Your password is changed. Every other device signed in with it is signed out.');
    expect(input('Current password').value).toBe('');
    expect(input('New password').value).toBe('');
    expect(changes).toBe(1);
  });

  it('given a new password accepted, when done, then the browser’s password manager is given it for the account, once', async () => {
    await fill('correct horse', 'new horse staple');
    expect(remembered).toEqual([]);

    http.expectOne(CHANGE).flush(null, { status: 204, statusText: 'No Content' });
    await fixture.whenStable();

    expect(remembered).toEqual([['maria@canteen.example', 'new horse staple']]);
  });

  it('given a confirmation that differs, when sent, then nothing is sent and the mismatch shows under Confirm password until a password changes', async () => {
    await fill('correct horse', 'new horse staple', 'new horse stapel');

    expect(message('Confirm password')).toBe('The passwords do not match.');
    type('Confirm password', 'new horse staple');
    fixture.detectChanges();
    expect(message('Confirm password')).toBe('');
  });

  it('given a wrong current password, when refused, then the message shows under Current password', async () => {
    await fill('wrong horse', 'new horse staple');

    refuse('Account.CurrentPasswordWrong', 422);
    await fixture.whenStable();
    expect(remembered).toEqual([]);

    expect(message('Current password')).toBe('Your current password is not right. Type the one you sign in with now.');
    expect(changes).toBe(0);
  });

  it('given a short new password, when refused, then the API’s words show under New password', async () => {
    await fill('correct horse', 'short');

    http.expectOne(CHANGE).flush(
      { code: 'Account.PasswordTooShort', detail: 'Password must have at least 8 characters.' },
      { status: 400, statusText: 'Bad Request' });
    await fixture.whenStable();

    expect(message('New password')).toBe('Password must have at least 8 characters.');
  });

  it('given any other refusal, when it fails, then the banner says so', async () => {
    await fill('correct horse', 'new horse staple');

    refuse('Concurrency.Conflict', 409);
    await fixture.whenStable();

    expect(page().querySelector('[role="alert"]')!.textContent).toContain('Someone else changed this at the same moment.');
  });

  it('given a refusal without a code, when it fails, then the fallback says the password was not changed', async () => {
    await fill('correct horse', 'new horse staple');

    http.expectOne(CHANGE).flush(null, { status: 500, statusText: 'Server Error' });
    await fixture.whenStable();

    expect(page().querySelector('[role="alert"]')!.textContent).toContain('The password could not be changed. Try again.');
  });
});
