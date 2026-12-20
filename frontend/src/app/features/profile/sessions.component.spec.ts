import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SessionsComponent } from './sessions.component';
import { SignInSession } from '../../core/models/api.models';
import { SessionStore } from '../../core/state/session.store';
import { account, problem, settings } from '../../../testing/api-fakes';
import { words } from '../../../testing/dom';

@Component({ selector: 'cc-host', imports: [SessionsComponent], template: '<cc-sessions />' })
class HostComponent {}

@Component({ selector: 'cc-page-stub', template: 'page' })
class PageStubComponent {}

const SESSIONS = '/api/v1/me/sessions';

function session(overrides: Partial<SignInSession> = {}): SignInSession {
  return {
    id: 'session-1', device: 'Edge · Windows', signedInAtUtc: '2026-11-02T07:15:00Z', lastSeenAtUtc: '2026-11-02T07:15:00Z',
    current: false, ...overrides
  };
}

const HERE = session({ id: 'here', device: 'Edge · Windows', current: true });
const PHONE = session({ id: 'phone', device: 'Safari · iPhone', lastSeenAtUtc: '2026-11-01T16:40:00Z' });
const TOOL = session({ id: 'tool', device: null, lastSeenAtUtc: '2026-10-30T08:00:00Z' });

// Where the account is signed in (R44, D78, routes 64 to 66): the list, ending one device, and Sign out everywhere.
describe('SessionsComponent', () => {
  let harness: RouterTestingHarness;
  let http: HttpTestingController;
  const doc = () => harness.routeNativeElement!.ownerDocument;
  const row = (id: string) => doc().querySelector(`[data-session="${id}"]`) as HTMLTableRowElement | null;
  const endButton = (id: string) => row(id)!.querySelector('[data-end]') as HTMLButtonElement;
  const everywhere = () => doc().querySelector('[data-everywhere]') as HTMLButtonElement;

  async function open(role: 'Student' | 'Manager', sessions: SignInSession[]): Promise<void> {
    TestBed.inject(SessionStore).signedIn(account({ role }));
    harness = await RouterTestingHarness.create('/me');
    http.expectOne('/api/v1/canteen/settings').flush(settings());
    http.expectOne(SESSIONS).flush({ sessions });
    harness.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([
        { path: 'me', component: HostComponent },
        { path: 'sign-in', component: PageStubComponent },
        { path: 'staff/sign-in', component: PageStubComponent }
      ])]
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('given three sessions, when shown, then this device is marked with no Sign out and the others show when they were last active', async () => {
    await open('Student', [HERE, PHONE, TOOL]);

    expect(words(row('here')!)).toContain('Edge · Windows');
    expect(row('here')!.querySelector('[data-current]')!.textContent!.trim()).toBe('This device');
    expect(row('here')!.querySelector('[data-end]')).toBeNull();
    expect(words(row('phone')!)).toContain('Sun 1 Nov, 18:40');
    expect(words(row('phone')!)).toContain('Signed in Mon 2 Nov, 09:15');
    expect(words(row('tool')!)).toContain('Unknown device');
    expect(endButton('tool').getAttribute('aria-label')).toBe('Sign out Unknown device');
  });

  it('given the list fails, when it answers, then the section says so', async () => {
    TestBed.inject(SessionStore).signedIn(account());
    harness = await RouterTestingHarness.create('/me');
    http.expectOne('/api/v1/canteen/settings').flush(settings());
    http.expectOne(SESSIONS).flush(null, { status: 500, statusText: 'Server Error' });
    harness.detectChanges();

    expect(doc().querySelector('[role="alert"]')!.textContent).toContain('Where you are signed in could not be loaded.');
    expect(everywhere()).toBeNull();
  });

  it('given another device, when its Sign out is pressed, then it stays focused and aria-disabled while the request runs', async () => {
    await open('Student', [HERE, PHONE]);
    endButton('phone').focus();

    endButton('phone').click();
    harness.detectChanges();

    const request = http.expectOne(`${SESSIONS}/phone`);
    expect(request.request.method).toBe('DELETE');
    expect(endButton('phone').disabled).toBe(false);
    expect(endButton('phone').getAttribute('aria-disabled')).toBe('true');
    expect(doc().activeElement).toBe(endButton('phone'));
    request.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('given a pressed Sign out is on its way, when pressed again, then nothing more is sent', async () => {
    await open('Student', [HERE, PHONE]);
    endButton('phone').click();
    harness.detectChanges();

    endButton('phone').click();

    http.expectOne(`${SESSIONS}/phone`).flush(null, { status: 204, statusText: 'No Content' });
  });

  it('given the last other device, when signed out, then its row goes and the focus moves to Sign out everywhere', async () => {
    await open('Student', [HERE, PHONE]);
    endButton('phone').click();

    http.expectOne(`${SESSIONS}/phone`).flush(null, { status: 204, statusText: 'No Content' });
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();

    expect(row('phone')).toBeNull();
    expect(doc().activeElement).toBe(everywhere());
  });

  it('given two other devices, when the first is signed out, then the focus moves to the next one’s Sign out', async () => {
    await open('Student', [HERE, PHONE, TOOL]);
    endButton('phone').click();

    http.expectOne(`${SESSIONS}/phone`).flush(null, { status: 204, statusText: 'No Content' });
    harness.detectChanges();
    await harness.fixture.whenStable();
    harness.detectChanges();

    expect(doc().activeElement).toBe(endButton('tool'));
  });

  it('given a device already signed out, when its Sign out is refused with Session.NotFound, then its row goes and the message says so', async () => {
    await open('Student', [HERE, PHONE]);
    endButton('phone').click();
    const refusal = problem('Session.NotFound', 404);

    http.expectOne(`${SESSIONS}/phone`).flush(refusal.body, refusal.init);
    harness.detectChanges();

    expect(row('phone')).toBeNull();
    expect(doc().querySelector('[data-sessions-error]')!.textContent).toContain('That device was already signed out.');
  });

  it('given the server fails, when a Sign out is answered, then the row stays and the message says to try again', async () => {
    await open('Student', [HERE, PHONE]);
    endButton('phone').click();

    http.expectOne(`${SESSIONS}/phone`).flush(null, { status: 500, statusText: 'Server Error' });
    harness.detectChanges();

    expect(row('phone')).not.toBeNull();
    expect(endButton('phone').hasAttribute('aria-disabled')).toBe(false);
    expect(doc().querySelector('[data-sessions-error]')!.textContent).toContain('That device could not be signed out.');
  });

  it('given a student, when Sign out everywhere is answered, then the session ends here and the student sign-in page says so', async () => {
    await open('Student', [HERE, PHONE]);

    everywhere().click();
    harness.detectChanges();
    expect(everywhere().disabled).toBe(true);
    expect(words(everywhere())).toBe('Signing out…');
    const request = http.expectOne(SESSIONS);
    expect(request.request.method).toBe('DELETE');
    request.flush(null, { status: 204, statusText: 'No Content' });
    await harness.fixture.whenStable();

    expect(TestBed.inject(SessionStore).account()).toBeNull();
    expect(TestBed.inject(Router).url).toBe('/sign-in?reason=everywhere');
  });

  it('given a manager, when Sign out everywhere is answered, then the staff sign-in page opens', async () => {
    await open('Manager', [HERE]);

    everywhere().click();
    http.expectOne(SESSIONS).flush(null, { status: 204, statusText: 'No Content' });
    await harness.fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/staff/sign-in?reason=everywhere');
  });

  it('given the server fails, when Sign out everywhere is answered, then the account stays signed in and the message says to try again', async () => {
    await open('Student', [HERE]);

    everywhere().click();
    http.expectOne(SESSIONS).flush(null, { status: 500, statusText: 'Server Error' });
    harness.detectChanges();

    expect(TestBed.inject(SessionStore).account()).not.toBeNull();
    expect(everywhere().disabled).toBe(false);
    expect(doc().querySelector('[data-sessions-error]')!.textContent).toContain('You could not be signed out everywhere.');
  });
});
