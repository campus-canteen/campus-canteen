import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AccountCardComponent } from './account-card.component';
import { AccountRole } from '../../core/models/api.models';
import { SessionStore } from '../../core/state/session.store';
import { account } from '../../../testing/api-fakes';

@Component({ selector: 'cc-host', imports: [AccountCardComponent], template: '<cc-account-card />' })
class HostPageComponent {}

@Component({ selector: 'cc-rail-host', imports: [AccountCardComponent], template: '<cc-account-card [rail]="true" />' })
class RailHostPageComponent {}

@Component({ selector: 'cc-page-stub', template: 'signed out' })
class PageStubComponent {}

describe('AccountCardComponent', () => {
  let harness: RouterTestingHarness;
  let http: HttpTestingController;
  const doc = () => harness.routeNativeElement!.ownerDocument;
  const signOutButton = () => doc().querySelector('cc-account-card button') as HTMLButtonElement;

  const open = async (role: AccountRole, url = '/here') => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([
        { path: 'here', component: HostPageComponent },
        { path: 'rail', component: RailHostPageComponent },
        { path: 'sign-in', component: PageStubComponent },
        { path: 'staff/sign-in', component: PageStubComponent },
        { path: 'admin/sign-in', component: PageStubComponent }
      ])]
    });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(SessionStore).signedIn(account({ role }));
    harness = await RouterTestingHarness.create(url);
  };

  afterEach(() => http.verify());

  it('given the rail’s card, when shown, then it names the account and its email', async () => {
    await open('Manager', '/rail');

    expect(doc().querySelector('cc-account-card')!.textContent).toContain('Ana Pop (SYNTHETIC)');
    expect(doc().querySelector('cc-account-card')!.textContent).toContain('ana.pop@student.example');
  });

  for (const [role, signIn] of [['Student', '/sign-in'], ['Manager', '/staff/sign-in'], ['CounterStaff', '/staff/sign-in'], ['Administrator', '/admin/sign-in']] as const) {
    it(`given a ${role}, when signing out, then the API signs out and the ${signIn} page opens with nobody signed in`, async () => {
      await open(role);

      signOutButton().click();
      harness.detectChanges();
      expect(signOutButton().disabled).toBe(true);
      const request = http.expectOne('/api/v1/auth/sign-out');
      request.flush(null, { status: 204, statusText: 'No Content' });
      await harness.fixture.whenStable();

      expect(request.request.method).toBe('POST');
      expect(TestBed.inject(Router).url).toBe(signIn);
      expect(TestBed.inject(SessionStore).account()).toBeNull();
    });
  }

  it('given the API unreachable, when signing out, then it says so and stays signed in', async () => {
    await open('Student');

    signOutButton().click();
    http.expectOne('/api/v1/auth/sign-out').error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' });
    harness.detectChanges();

    expect(doc().querySelector('[role="alert"]')!.textContent).toContain('The canteen server is not reachable');
    expect(signOutButton().disabled).toBe(false);
    expect(TestBed.inject(SessionStore).account()).not.toBeNull();
    expect(TestBed.inject(Router).url).toBe('/here');
  });

  it('given Me’s card, when shown, then it is Sign out alone (Me has its own Account and Change password sections)', async () => {
    await open('Student');

    expect(doc().querySelector('cc-account-card')!.textContent!.trim()).toBe('Sign out');
    expect(doc().querySelector('[data-open-change-password]')).toBeNull();
    expect(doc().querySelector('cc-change-password')).toBeNull();
  });

  it('given the rail’s card, when Change password is pressed, then a dialog of that name opens with the form, and Close shuts it', async () => {
    await open('Manager', '/rail');
    const dialog = () => doc().querySelector('cc-account-card dialog') as HTMLDialogElement;
    expect(dialog().hasAttribute('open')).toBe(false);

    (doc().querySelector('[data-open-change-password]') as HTMLButtonElement).click();
    harness.detectChanges();

    expect(dialog().hasAttribute('open')).toBe(true);
    expect(dialog().querySelector('h2')!.textContent!.trim()).toBe('Change password');
    expect(dialog().querySelector('cc-change-password')).not.toBeNull();
    (dialog().querySelector('[data-dialog-close]') as HTMLButtonElement).click();
    harness.detectChanges();
    expect(dialog().hasAttribute('open')).toBe(false);
    expect(dialog().querySelector('cc-change-password')).toBeNull();
  });

  it('given nobody signed in, when shown, then it shows nothing', async () => {
    await open('Student');

    TestBed.inject(SessionStore).ended();
    harness.detectChanges();

    expect(doc().querySelector('cc-account-card')!.textContent!.trim()).toBe('');
  });
});
