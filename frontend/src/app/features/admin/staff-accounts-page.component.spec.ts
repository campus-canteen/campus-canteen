import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { StaffAccountsPageComponent } from './staff-accounts-page.component';
import { ForecastLogComponent } from './forecast-log.component';
import { StaffAccount } from '../../core/models/api.models';
import { SAVE_FILE } from '../../core/export/csv';
import { problem, staffAccount } from '../../../testing/api-fakes';
import { SavedFile, cellWords, csvLines, recordSaves, words } from '../../../testing/dom';

const STAFF = '/api/v1/accounts/staff';

/** The forecast log section has its own spec; here it stands in without asking the API anything. */
@Component({ selector: 'cc-forecast-log', template: '<p>Forecast log section</p>' })
class ForecastLogStubComponent {}

// The administrator's page (R18): the staff list, the add form, and per account a role switch and deactivate/reactivate.
describe('StaffAccountsPageComponent', () => {
  let fixture: ComponentFixture<StaffAccountsPageComponent>;
  let http: HttpTestingController;
  const page = () => fixture.nativeElement as HTMLElement;
  const text = () => page().textContent ?? '';
  const button = (name: string) => Array.from(page().querySelectorAll('button'))
    .find(b => (b.getAttribute('aria-label') ?? b.textContent!.trim()) === name) as HTMLButtonElement;
  const input = (label: string) => Array.from(page().querySelectorAll('cc-field'))
    .find(field => field.querySelector('span')!.textContent!.trim() === label)!.querySelector('input') as HTMLInputElement;
  const fieldMessage = (label: string) => Array.from(page().querySelectorAll('cc-field'))
    .find(field => field.querySelector('span')!.textContent!.trim() === label)!.querySelector('p')?.textContent ?? '';
  const rows = () => Array.from(page().querySelectorAll('tbody tr')).map(words);
  const status = () => page().querySelector('[role="status"]')?.textContent ?? '';
  const alert = () => page().querySelector('[role="alert"]')?.textContent ?? '';
  const type = (label: string, value: string) => {
    input(label).value = value;
    input(label).dispatchEvent(new Event('input'));
  };
  const answerLoad = async (staff: StaffAccount[]) => {
    http.expectOne(STAFF).flush(staff);
    await fixture.whenStable();
  };
  const addDialog = () => page().querySelector('dialog')!;
  /** Opens the dialog; the form writes its empty fields a moment later, so typing waits for it. */
  const openAdd = async () => {
    button('Add a staff account').click();
    fixture.detectChanges();
    await fixture.whenStable();
  };
  const fillForm = async (role: 'Manager' | 'Counter staff' = 'Counter staff') => {
    await openAdd();
    type('Name', ' Ion Cook ');
    type('Email', ' cook@canteen.example ');
    type('First password', 'first-password');
    fixture.detectChanges();
    button(role).click();
    await fixture.whenStable();
  };

  const manager = staffAccount({ id: '0195f100-0000-7000-8000-000000000001', name: 'Maria Manager (SYNTHETIC)', email: 'maria@canteen.example' });
  const counter = staffAccount({ id: '0195f100-0000-7000-8000-000000000002', name: 'Ion Counter (SYNTHETIC)', email: 'ion@canteen.example', role: 'CounterStaff', isActive: false });

  let saved: SavedFile[];

  beforeEach(() => {
    saved = [];
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), { provide: SAVE_FILE, useValue: recordSaves(saved) }] });
    TestBed.overrideComponent(StaffAccountsPageComponent, { remove: { imports: [ForecastLogComponent] }, add: { imports: [ForecastLogStubComponent] } });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(StaffAccountsPageComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('given the request running, when shown, then it says the accounts are loading', () => {
    fixture.detectChanges();

    expect(text()).toContain('Loading the staff accounts.');
    http.expectOne(STAFF).flush([]);
  });

  it('given staff accounts, when loaded, then each is a row with its name, email, role and status, and the count of active ones', async () => {
    await answerLoad([manager, counter]);

    const cells = Array.from(page().querySelectorAll('table[data-staff] tbody tr')).map(row => cellWords(row).slice(0, 4));
    expect(cells).toEqual([
      ['Maria Manager (SYNTHETIC)', 'maria@canteen.example', 'Manager', 'Active'],
      ['Ion Counter (SYNTHETIC)', 'ion@canteen.example', 'Counter staff', 'Deactivated']
    ]);
    expect(text()).toContain('(1 active of 2)');
    expect(cellWords(page().querySelector('table[data-staff] thead tr')!, 'th')).toEqual(['Name', 'Email', 'Role', 'Status', 'Actions']);
  });

  it('given the page, when shown, then the forecast log section follows the accounts', async () => {
    await answerLoad([manager]);

    fixture.detectChanges();

    const sections = Array.from(page().querySelectorAll('section, cc-forecast-log')).map(element => element.tagName.toLowerCase());
    expect(sections.at(-1)).toBe('cc-forecast-log');
    expect(text()).toContain('Forecast log section');
  });

  it('given staff accounts, when Export CSV is clicked, then it saves what the table shows, in a file without a date', async () => {
    await answerLoad([manager, counter]);

    button('Export CSV').click();

    expect(saved.map(file => file.fileName)).toEqual(['campuscanteen-staff-accounts.csv']);
    expect(await csvLines(saved[0])).toEqual([
      'Name,Email,Role,Status',
      'Maria Manager (SYNTHETIC),maria@canteen.example,Manager,Active',
      'Ion Counter (SYNTHETIC),ion@canteen.example,Counter staff,Deactivated',
      ''
    ]);
  });

  it('given an active manager and a deactivated counter, when loaded, then each row offers the other role and the opposite of its status', async () => {
    await answerLoad([manager, counter]);

    expect(button('Make counter staff: Maria Manager (SYNTHETIC)')).toBeTruthy();
    expect(button('Deactivate Maria Manager (SYNTHETIC)')).toBeTruthy();
    expect(button('Make manager: Ion Counter (SYNTHETIC)')).toBeTruthy();
    expect(button('Reactivate Ion Counter (SYNTHETIC)')).toBeTruthy();
    expect(button('Deactivate Ion Counter (SYNTHETIC)')).toBeUndefined();
  });

  it('given no staff accounts, when loaded, then it says so and how to add one', async () => {
    await answerLoad([]);

    expect(text()).toContain('No staff accounts yet.');
    expect(page().querySelector('table')).toBeNull();
  });

  it('given the list cannot be loaded, when shown, then the API message shows and no empty state', async () => {
    http.expectOne(STAFF).flush(problem('Auth.Forbidden', 403).body, problem('Auth.Forbidden', 403).init);
    await fixture.whenStable();

    expect(alert()).toContain('Your account cannot do this.');
    expect(text()).not.toContain('No staff accounts yet.');
  });

  it('given an empty form or no role chosen, when shown, then Add account is disabled', async () => {
    await answerLoad([]);
    await openAdd();
    type('Name', 'Ion Cook');
    type('Email', 'cook@canteen.example');
    type('First password', 'first-password');

    fixture.detectChanges();

    expect(button('Add account').disabled).toBe(true);
  });

  it('given the first password, when shown, then it is hidden and Show password lets the administrator read it out', async () => {
    await answerLoad([]);
    await openAdd();
    type('First password', 'first-password');
    expect(input('First password').type).toBe('password');
    expect(input('First password').getAttribute('autocomplete')).toBe('new-password');

    button('Show password').click();
    fixture.detectChanges();

    expect(input('First password').type).toBe('text');
    expect(input('First password').value).toBe('first-password');
    expect(button('Hide password').getAttribute('aria-pressed')).toBe('true');
  });

  it('given a role chosen, when shown, then only that chip is pressed', async () => {
    await answerLoad([]);
    await openAdd();

    button('Manager').click();
    fixture.detectChanges();

    expect(button('Manager').getAttribute('aria-pressed')).toBe('true');
    expect(button('Counter staff').getAttribute('aria-pressed')).toBe('false');
  });

  it('given a filled form, when adding, then the API gets the trimmed account, the form empties, a message names the person and the list reloads', async () => {
    await answerLoad([manager]);
    await fillForm();

    button('Add account').click();
    const request = http.expectOne(r => r.method === 'POST' && r.url === STAFF);
    request.flush(staffAccount({ name: 'Ion Cook', email: 'cook@canteen.example', role: 'CounterStaff' }));
    await answerLoad([manager, staffAccount({ name: 'Ion Cook', email: 'cook@canteen.example', role: 'CounterStaff' })]);

    expect(request.request.body).toEqual({ name: 'Ion Cook', email: 'cook@canteen.example', password: 'first-password', role: 'CounterStaff' });
    expect(status()).toContain('Ion Cook can now sign in at Staff sign-in as counter staff.');
    expect(addDialog().hasAttribute('open')).toBe(false);
    await openAdd();
    await fixture.whenStable();
    expect(input('Name').value).toBe('');
    expect(input('First password').value).toBe('');
    expect(button('Counter staff').getAttribute('aria-pressed')).toBe('false');
    expect(rows().length).toBe(2);
  });

  it('given the request running, when adding, then Add account is disabled and says it is adding', async () => {
    await answerLoad([]);
    await fillForm();

    button('Add account').click();
    fixture.detectChanges();

    expect(button('Adding').disabled).toBe(true);
    http.expectOne(r => r.method === 'POST').flush(staffAccount());
    http.expectOne(STAFF).flush([]);
  });

  const fieldErrors: [string, string, string][] = [
    ['Account.EmailTaken', 'Email', 'An account with this email already exists, a student’s or a staff member’s.'],
    ['Account.EmailInvalid', 'Email', 'Enter an email like name@example.com.'],
    ['Account.NameRequired', 'Name', 'Enter your name.'],
    ['Account.PasswordTooShort', 'First password', 'Account.PasswordTooShort (detail from the API)']
  ];
  for (const [code, field, message] of fieldErrors) {
    it(`given ${code}, when adding, then the message shows under ${field} and the form keeps its values`, async () => {
      await answerLoad([]);
      await fillForm();

      button('Add account').click();
      http.expectOne(r => r.method === 'POST').flush(problem(code, 400).body, problem(code, 400).init);
      await fixture.whenStable();

      expect(fieldMessage(field)).toContain(message);
      expect(alert()).toBe('');
      expect(input('Name').value).toBe(' Ion Cook ');
    });
  }

  it('given a form half typed, when the dialog is closed and opened again, then the name stays and the password is gone', async () => {
    await answerLoad([]);
    await fillForm();

    addDialog().querySelector<HTMLButtonElement>('[data-dialog-close]')!.click();
    fixture.detectChanges();
    await openAdd();
    await fixture.whenStable();

    expect(input('Name').value).toBe(' Ion Cook ');
    expect(input('First password').value).toBe('');
  });

  it('given a refusal that belongs to no field, when adding, then it shows in the dialog, which stays open', async () => {
    await answerLoad([]);
    await fillForm();

    button('Add account').click();
    http.expectOne(r => r.method === 'POST').flush(problem('Account.RoleNotStaff', 400).body, problem('Account.RoleNotStaff', 400).init);
    await fixture.whenStable();

    expect(addDialog().querySelector('[role="alert"]')!.textContent).toContain('Choose Manager or Counter staff.');
    expect(addDialog().hasAttribute('open')).toBe(true);
  });

  it('given a manager, when switching the role, then the API gets the new role only, the row shows it and a message says they sign in again', async () => {
    await answerLoad([manager, counter]);

    button('Make counter staff: Maria Manager (SYNTHETIC)').click();
    const request = http.expectOne(`${STAFF}/${manager.id}`);
    request.flush({ ...manager, role: 'CounterStaff' });
    await fixture.whenStable();

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ role: 'CounterStaff' });
    expect(rows()[0]).toContain('Counter staff Active');
    expect(status()).toContain('Maria Manager (SYNTHETIC) is now counter staff. They sign in again to continue.');
  });

  it('given counter staff, when switching the role, then the API gets Manager and a message says they are now manager', async () => {
    await answerLoad([counter]);

    button('Make manager: Ion Counter (SYNTHETIC)').click();
    const request = http.expectOne(`${STAFF}/${counter.id}`);
    request.flush({ ...counter, role: 'Manager' });
    await fixture.whenStable();

    expect(request.request.body).toEqual({ role: 'Manager' });
    expect(rows()[0]).toContain('Manager Deactivated');
    expect(status()).toContain('Ion Counter (SYNTHETIC) is now manager. They sign in again to continue.');
  });

  it('given an active manager, when deactivating, then the API gets isActive false and the row says Deactivated with Reactivate', async () => {
    await answerLoad([manager]);

    button('Deactivate Maria Manager (SYNTHETIC)').click();
    const request = http.expectOne(`${STAFF}/${manager.id}`);
    request.flush({ ...manager, isActive: false });
    await fixture.whenStable();

    expect(request.request.body).toEqual({ isActive: false });
    expect(rows()[0]).toContain('Manager Deactivated');
    expect(button('Reactivate Maria Manager (SYNTHETIC)')).toBeTruthy();
    expect(status()).toContain('is deactivated and signed out.');
    expect(text()).toContain('(0 active of 1)');
  });

  it('given a deactivated account, when reactivating, then the API gets isActive true and the row says Active', async () => {
    await answerLoad([counter]);

    button('Reactivate Ion Counter (SYNTHETIC)').click();
    const request = http.expectOne(`${STAFF}/${counter.id}`);
    request.flush({ ...counter, isActive: true });
    await fixture.whenStable();

    expect(request.request.body).toEqual({ isActive: true });
    expect(rows()[0]).toContain('Counter staff Active');
    expect(status()).toContain('Ion Counter (SYNTHETIC) is active again and can sign in.');
  });

  it('given a change running, when shown, then only that row’s buttons are disabled', async () => {
    await answerLoad([manager, counter]);

    button('Deactivate Maria Manager (SYNTHETIC)').click();
    fixture.detectChanges();

    expect(button('Make counter staff: Maria Manager (SYNTHETIC)').disabled).toBe(true);
    expect(button('Deactivate Maria Manager (SYNTHETIC)').disabled).toBe(true);
    expect(button('Reactivate Ion Counter (SYNTHETIC)').disabled).toBe(false);
    http.expectOne(`${STAFF}/${manager.id}`).flush({ ...manager, isActive: false });
  });

  it('given the account is no longer staff, when changing it, then the page says so and reloads the list', async () => {
    await answerLoad([manager, counter]);

    button('Deactivate Maria Manager (SYNTHETIC)').click();
    http.expectOne(`${STAFF}/${manager.id}`).flush(problem('Account.NotFound', 404).body, problem('Account.NotFound', 404).init);
    await answerLoad([counter]);

    expect(alert()).toContain('That account is not a staff account any more.');
    expect(rows().length).toBe(1);
  });

  describe('Reset password (R26, PW3)', () => {
    const dialog = () => page().querySelectorAll('dialog')[1] as HTMLDialogElement;
    const RESET = `${STAFF}/${manager.id}/password`;
    const openReset = async () => {
      await answerLoad([manager, counter]);
      button('Reset password for Maria Manager (SYNTHETIC)').click();
      fixture.detectChanges();
    };
    const setPassword = async (password = 'second-password', confirm = password) => {
      type('New password', password);
      type('Confirm password', confirm);
      fixture.detectChanges();
      button('Set password').click();
      await fixture.whenStable();
    };

    it('given the list, when shown, then the dialog is closed', async () => {
      await answerLoad([manager, counter]);

      expect(dialog().hasAttribute('open')).toBe(false);
    });

    it('given a row, when Reset password is pressed, then a dialog names the person and gives password managers their email', async () => {
      await openReset();

      expect(dialog().hasAttribute('open')).toBe(true);
      expect(dialog().querySelector('h2')!.textContent!.trim()).toBe('Reset password');
      expect(words(dialog())).toContain('A new password for Maria Manager (SYNTHETIC) .');
      const username = dialog().querySelector('input[autocomplete="username"]') as HTMLInputElement;
      expect(username.value).toBe('maria@canteen.example');
      expect(username.hidden).toBe(true);
      expect(input('New password').getAttribute('autocomplete')).toBe('new-password');
      expect(button('Set password').disabled).toBe(true);
    });

    it('given a new password, when set, then it PUTs it, closes the dialog and says the person is signed out', async () => {
      await openReset();

      await setPassword();
      expect((dialog().querySelector('button[type="submit"]') as HTMLButtonElement).disabled).toBe(true);
      const request = http.expectOne(RESET);
      request.flush(null, { status: 204, statusText: 'No Content' });
      await fixture.whenStable();

      expect(request.request.method).toBe('PUT');
      expect(request.request.body).toEqual({ password: 'second-password' });
      expect(dialog().hasAttribute('open')).toBe(false);
      expect(status()).toContain('Maria Manager (SYNTHETIC) has a new password and is signed out. Tell it to them.');
    });

    it('given a confirmation that differs, when set, then nothing is sent and the mismatch shows under Confirm password until a password changes', async () => {
      await openReset();

      await setPassword('second-password', 'second-pasword');

      expect(fieldMessage('Confirm password')).toBe('The passwords do not match.');
      type('Confirm password', 'second-password');
      fixture.detectChanges();
      expect(fieldMessage('Confirm password')).toBe('');
    });

    it('given a short password, when refused, then the API’s words show under New password and the dialog stays', async () => {
      await openReset();
      await setPassword('short');

      http.expectOne(RESET).flush(
        { code: 'Account.PasswordTooShort', detail: 'Password must have at least 8 characters.' },
        { status: 400, statusText: 'Bad Request' });
      await fixture.whenStable();

      expect(fieldMessage('New password')).toBe('Password must have at least 8 characters.');
      expect(dialog().hasAttribute('open')).toBe(true);
    });

    it('given the account is no longer staff, when set, then the dialog closes, the page says so and reloads the list', async () => {
      await openReset();
      await setPassword();

      http.expectOne(RESET).flush(problem('Account.NotFound', 404).body, problem('Account.NotFound', 404).init);
      await answerLoad([counter]);

      expect(dialog().hasAttribute('open')).toBe(false);
      expect(alert()).toContain('That account is not a staff account any more.');
      expect(rows().length).toBe(1);
    });

    it('given any other refusal, when set, then the dialog says so', async () => {
      await openReset();
      await setPassword();

      http.expectOne(RESET).flush(null, { status: 500, statusText: 'Server Error' });
      await fixture.whenStable();

      expect(dialog().querySelector('[role="alert"]')!.textContent).toContain('The password could not be set. Try again.');
      expect(dialog().hasAttribute('open')).toBe(true);
    });

    it('given the dialog open, when Cancel is pressed, then it closes and nothing is sent', async () => {
      await openReset();

      button('Cancel').click();
      fixture.detectChanges();

      expect(dialog().hasAttribute('open')).toBe(false);
    });

    it('given a password being set, when Close is pressed, then the dialog stays until the answer', async () => {
      await openReset();
      await setPassword();

      (dialog().querySelector('[data-dialog-close]') as HTMLButtonElement).click();
      fixture.detectChanges();

      expect(dialog().hasAttribute('open')).toBe(true);
      http.expectOne(RESET).flush(null, { status: 204, statusText: 'No Content' });
    });
  });
});
