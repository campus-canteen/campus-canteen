import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { DeleteAccountComponent } from './delete-account.component';
import { SessionStore } from '../../core/state/session.store';
import { AllergenFilterStore } from '../../core/state/allergen-filter.store';
import { account, problem } from '../../../testing/api-fakes';

@Component({ selector: 'cc-page-stub', template: 'page' })
class PageStubComponent {}

@Component({ selector: 'cc-host', imports: [DeleteAccountComponent], template: '<cc-delete-account email="ana.pop@info.uaic.ro" />' })
class HostComponent {}

const ME = '/api/v1/me';

// *Delete my account* (D68, R37, route 52): the password in a dialog, the API's refusals said, then signed out.
describe('DeleteAccountComponent', () => {
  let harness: RouterTestingHarness;
  let http: HttpTestingController;
  const doc = () => harness.routeNativeElement!.ownerDocument;
  const dialog = () => doc().querySelector('dialog') as HTMLDialogElement;
  const password = () => doc().querySelector('input[name="current-password"]') as HTMLInputElement;
  const confirm = () => doc().querySelector('[data-confirm-delete]') as HTMLButtonElement;
  const open = () => {
    (doc().querySelector('[data-open-delete]') as HTMLButtonElement).click();
    harness.detectChanges();
  };
  const type = (value: string) => {
    password().value = value;
    password().dispatchEvent(new Event('input'));
    harness.detectChanges();
  };
  const submit = () => {
    doc().querySelector('form[data-delete-account]')!.dispatchEvent(new Event('submit'));
    harness.detectChanges();
  };

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([
        { path: 'me', component: HostComponent }, { path: 'sign-in', component: PageStubComponent }, { path: 'orders', component: PageStubComponent }
      ])]
    });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(SessionStore).signedIn(account());
    harness = await RouterTestingHarness.create('/me');
  });

  afterEach(() => http.verify());

  it('given Delete my account, when pressed, then a dialog of that name asks for the password, with the email for the password manager', () => {
    open();

    expect(dialog().hasAttribute('open')).toBe(true);
    expect(dialog().querySelector('h2')!.textContent).toContain('Delete my account');
    expect(password().type).toBe('password');
    expect(password().autocomplete).toBe('current-password');
    expect((doc().querySelector('input[autocomplete="username"]') as HTMLInputElement).value).toBe('ana.pop@info.uaic.ro');
    expect(confirm().disabled).toBe(true);
  });

  it('given the password, when confirmed and the API agrees, then the session ends here and the sign-in page says so', async () => {
    TestBed.inject(AllergenFilterStore).toggle('Milk');
    open();
    type('correct horse');

    submit();
    const request = http.expectOne(ME);
    expect(request.request.method).toBe('DELETE');
    expect(request.request.body).toEqual({ password: 'correct horse' });
    request.flush(null, { status: 204, statusText: 'No Content' });
    await harness.fixture.whenStable();

    expect(TestBed.inject(SessionStore).account()).toBeNull();
    expect(TestBed.inject(AllergenFilterStore).avoided()).toEqual([]);
    expect(TestBed.inject(Router).url).toBe('/sign-in?reason=deleted');
  });

  it('given a wrong password, when confirmed, then the message shows under the field and the dialog stays', () => {
    open();
    type('wrong');
    submit();
    const refusal = problem('Account.CurrentPasswordWrong', 422);
    http.expectOne(ME).flush(refusal.body, refusal.init);
    harness.detectChanges();

    expect(doc().querySelector('cc-field')!.textContent).toContain('Your current password is not right.');
    expect(dialog().hasAttribute('open')).toBe(true);
  });

  it('given an order still to collect, when confirmed, then the alert says to cancel or collect it and links to My orders', () => {
    open();
    type('correct horse');
    submit();
    const refusal = problem('Account.HasOrderToCollect', 409);
    http.expectOne(ME).flush(refusal.body, refusal.init);
    harness.detectChanges();

    const alert = dialog().querySelector('[role="alert"]')!;
    expect(alert.textContent).toContain('You still have an order to collect.');
    expect(alert.querySelector('a')!.getAttribute('href')).toBe('/orders');
    expect(TestBed.inject(SessionStore).account()).not.toBeNull();
  });

  it('given money in the wallet, when confirmed, then the alert says to ask the counter to pay it out, with no link', () => {
    open();
    type('correct horse');
    submit();
    const refusal = problem('Account.WalletNotEmpty', 409);
    http.expectOne(ME).flush(refusal.body, refusal.init);
    harness.detectChanges();

    const alert = dialog().querySelector('[role="alert"]')!;
    expect(alert.textContent).toContain('Ask the counter staff to pay it out');
    expect(alert.querySelector('a')).toBeNull();
  });

  it('given a refusal shown, when the dialog opens again, then it starts empty', async () => {
    open();
    type('correct horse');
    submit();
    const refusal = problem('Account.WalletNotEmpty', 409);
    http.expectOne(ME).flush(refusal.body, refusal.init);
    harness.detectChanges();
    (doc().querySelector('[data-dialog-close]') as HTMLButtonElement).click();
    harness.detectChanges();

    open();
    await harness.fixture.whenStable();

    expect(password().value).toBe('');
    expect(dialog().querySelector('[role="alert"]')).toBeNull();
  });
});
