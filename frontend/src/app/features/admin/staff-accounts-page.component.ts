import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { StaffAccount, StaffRole } from '../../core/models/api.models';
import { CsvColumn, csvFileName, csvTable } from '../../core/export/csv';
import { ButtonComponent } from '../../shared/ui/button.component';
import { ExportCsvComponent } from '../../shared/ui/export-csv.component';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';
import { ChipComponent } from '../../shared/ui/chip.component';
import { DialogComponent } from '../../shared/ui/dialog.component';
import { PASSWORDS_DIFFER } from '../../shared/ui/passwords';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';
import { RevealButtonComponent, SecretInputDirective } from '../../shared/ui/reveal.component';
import { IconComponent } from '../../shared/icon.component';
import { ForecastLogComponent } from './forecast-log.component';

type Field = 'name' | 'email' | 'password';

/** How each staff role reads on the page. */
export const STAFF_ROLE_LABEL: Readonly<Record<StaffRole, string>> = {
  Manager: $localize`:@@staff.role.manager:Manager`,
  CounterStaff: $localize`:@@staff.role.counterStaff:Counter staff`
};

const ACTIVE = $localize`:@@staff.active:Active`;
const DEACTIVATED = $localize`:@@staff.deactivated:Deactivated`;

/**
 * The sentences that name a role, one whole sentence per role (rule 17: never a role's label dropped into a sentence,
 * since its case and article change with the language).
 */
const ROLE_TEXTS: Readonly<Record<StaffRole, {
  make: string; makeNamed: (name: string) => string; created: (name: string) => string; switched: (name: string) => string;
}>> = {
  Manager: {
    make: $localize`:@@staff.make.manager:Make manager`,
    makeNamed: name => $localize`:@@staff.makeNamed.manager:Make manager: ${name}:name:`,
    created: name => $localize`:@@staff.created.manager:${name}:name: can now sign in at Staff sign-in as manager.`,
    switched: name => $localize`:@@staff.switched.manager:${name}:name: is now manager. They sign in again to continue.`
  },
  CounterStaff: {
    make: $localize`:@@staff.make.counterStaff:Make counter staff`,
    makeNamed: name => $localize`:@@staff.makeNamed.counterStaff:Make counter staff: ${name}:name:`,
    created: name => $localize`:@@staff.created.counterStaff:${name}:name: can now sign in at Staff sign-in as counter staff.`,
    switched: name => $localize`:@@staff.switched.counterStaff:${name}:name: is now counter staff. They sign in again to continue.`
  }
};

const STAFF_CSV: readonly CsvColumn<StaffAccount>[] = [
  { header: $localize`:@@field.name:Name`, value: account => account.name },
  { header: $localize`:@@field.email:Email`, value: account => account.email },
  { header: $localize`:@@staff.roleColumn:Role`, value: account => STAFF_ROLE_LABEL[account.role] },
  { header: $localize`:@@orders.status:Status`, value: account => (account.isActive ? ACTIVE : DEACTIVATED) }
];

/** The field a create error belongs to (`Account.Email*` to the email, and so on); anything else is a banner. */
function fieldOf(code: string): Field | null {
  if (code.startsWith('Account.Email')) return 'email';
  if (code.startsWith('Account.Name')) return 'name';
  if (code.startsWith('Account.Password')) return 'password';
  return null;
}

/**
 * Codes whose app-wide message is written for someone signing in; on this page the administrator acts on someone else's
 * account, so it says what happened to that account instead.
 */
const PAGE_MESSAGES: Readonly<Record<string, string>> = {
  'Account.EmailTaken': $localize`:@@staff.error.emailTaken:An account with this email already exists, a student’s or a staff member’s. Use another email.`,
  'Account.NotFound': $localize`:@@staff.error.notFound:That account is not a staff account any more. The list below is up to date again.`
};

function messageOf(error: unknown, fallback: string): string {
  return PAGE_MESSAGES[problemCode(error)] ?? problemMessage(error, fallback);
}

/**
 * The administrator's one page (R18, UC-18): the canteen's staff accounts, active or not, with a form to add one, and
 * per account a role switch and deactivate or reactivate. Students and administrators are not listed: the API serves
 * only staff here. A change takes effect at the person's next request (their session ends), so no confirmation is asked
 * for: every change can be undone from the same row. The accounts are one table at every width (D51, UI4), scrolling
 * sideways on a phone with the name in view, and *Export CSV* saves what it shows (no password: the API never sends one).
 * *Reset password* gives a staff account a new password in a dialog (R26, PW3), which signs that person out everywhere.
 * Below them, the forecast log's download (EX2), the one thing the administrator takes from the canteen's work.
 */
@Component({
  selector: 'cc-staff-accounts-page',
  imports: [IconComponent, FormsModule, ButtonComponent, ChipComponent, DialogComponent, FieldComponent, InputDirective, RevealButtonComponent, SecretInputDirective, TableFrameComponent, TableComponent, ExportCsvComponent, ForecastLogComponent],
  template: `
    <main class="mx-auto max-w-[1400px] px-4 py-6 md:px-8 md:py-8 xl:px-12">
      <div class="flex flex-wrap items-center justify-between gap-4">
        <h1 class="font-display text-page font-bold text-fg" i18n="@@nav.staffAccounts">Staff accounts</h1>
        <button ccButton type="button" (click)="adding.set(true)" aria-haspopup="dialog" data-add-account><cc-icon name="plus" /><ng-container i18n="@@staff.add">Add a staff account</ng-container></button>
      </div>
      <p class="mt-3 max-w-[65ch] text-base text-fg-muted" i18n="@@staff.intro">The canteen manager and counter staff. A change applies at the person’s next step: a deactivated account is signed out and cannot sign in again until it is reactivated.</p>

      <div aria-live="polite">
        @if (message()) { <p role="status" class="mt-8 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok">{{ message() }}</p> }
        @if (error()) { <p role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p> }
      </div>

      <section aria-labelledby="list-heading" class="mt-10">
        <div class="flex flex-wrap items-center justify-between gap-x-4 gap-y-2">
          <h2 id="list-heading" class="font-display text-section font-bold text-fg">
            <ng-container i18n="@@staff.accounts">Accounts</ng-container>@if (staff().length) {&ngsp;<span class="font-normal text-fg-muted" i18n="@@staff.activeOf">({{ activeCount() }} active of {{ staff().length }})</span> }
          </h2>
          <cc-export-csv [table]="csv()" />
        </div>
        @if (loading() && !staff().length) {
          <p class="mt-4 text-sm text-fg-muted" i18n="@@staff.loading">Loading the staff accounts.</p>
        } @else if (!staff().length && !error()) {
          <div class="mt-4 rounded border border-dashed border-rim-strong p-10 text-center">
            <p class="font-display text-xl font-bold text-fg" i18n="@@staff.none">No staff accounts yet.</p>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@staff.noneHint">Add the canteen manager and the counter staff.</p>
          </div>
        } @else {
          <cc-table-frame class="mt-4" label="Staff accounts" i18n-label="@@nav.staffAccounts">
            <table ccTable [stickyFirst]="true" data-staff>
              <thead>
                <tr>
                  <th scope="col" i18n="@@field.name">Name</th>
                  <th scope="col" i18n="@@field.email">Email</th>
                  <th scope="col" i18n="@@staff.roleColumn">Role</th>
                  <th scope="col" i18n="@@orders.status">Status</th>
                  <th scope="col"><span class="sr-only" i18n="@@orders.actions">Actions</span></th>
                </tr>
              </thead>
              <tbody>
                @for (account of staff(); track account.id) {
                  <tr [class.text-fg-muted]="!account.isActive">
                    <td class="min-w-[8rem] font-semibold" [class.text-fg]="account.isActive">{{ account.name }}</td>
                    <!-- An email never breaks: the frame scrolls instead (at 768 px the old table broke them mid-word). -->
                    <td class="whitespace-nowrap">{{ account.email }}</td>
                    <td class="whitespace-nowrap">{{ label(account.role) }}</td>
                    <td class="whitespace-nowrap">
                      @if (account.isActive) {
                        <span class="rounded bg-ok-soft px-2 py-0.5 font-semibold text-ok" i18n="@@staff.active">Active</span>
                      } @else {
                        <span class="rounded bg-sunken px-2 py-0.5 font-semibold text-fg-muted" i18n="@@staff.deactivated">Deactivated</span>
                      }
                    </td>
                    <!-- From 1024 px the actions wrap when the row has no room for all three (Romanian at 1440 px, #149); below it the frame
                         scrolls sideways as before (UI4). A button never breaks. -->
                    <td>
                      <div class="flex flex-nowrap justify-end gap-1.5 lg:flex-wrap">
                        <button ccButton size="sm" variant="secondary" type="button" class="whitespace-nowrap" [disabled]="busy() === account.id" (click)="switchRole(account)"
                                [attr.aria-label]="roleTexts[otherRole(account)].makeNamed(account.name)">{{ roleTexts[otherRole(account)].make }}</button>
                        @if (account.isActive) {
                          <button ccButton size="sm" variant="danger" type="button" class="whitespace-nowrap" [disabled]="busy() === account.id" (click)="setActive(account, false)"
                                  [attr.aria-label]="deactivateNamed(account.name)" i18n="@@staff.deactivate">Deactivate</button>
                        } @else {
                          <button ccButton size="sm" variant="secondary" type="button" class="whitespace-nowrap" [disabled]="busy() === account.id" (click)="setActive(account, true)"
                                  [attr.aria-label]="reactivateNamed(account.name)" i18n="@@staff.reactivate">Reactivate</button>
                        }
                        <button ccButton size="sm" variant="secondary" type="button" class="whitespace-nowrap" [disabled]="busy() === account.id" (click)="openReset(account)" aria-haspopup="dialog"
                                [attr.aria-label]="resetNamed(account.name)" i18n="@@staff.resetPassword">Reset password</button>
                      </div>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </cc-table-frame>
        }
      </section>

      <cc-forecast-log class="mt-10" />

      <cc-dialog heading="Add a staff account" i18n-heading="@@staff.add" [wide]="true" [open]="adding()" (closed)="closeAdd()">
        @if (adding()) {
          <form (ngSubmit)="create()" novalidate class="mt-4 grid items-start gap-5 md:grid-cols-2" data-new-account>
            <cc-field label="Name" i18n-label="@@field.name" [error]="fieldError().name ?? ''">
              <input ccInput name="name" autocomplete="off" [(ngModel)]="name">
            </cc-field>
            <cc-field label="Email" i18n-label="@@field.email" [error]="fieldError().email ?? ''">
              <input ccInput type="email" name="email" autocomplete="off" spellcheck="false" [(ngModel)]="email">
            </cc-field>
            <cc-field label="First password" i18n-label="@@staff.firstPassword" hint="8 characters or more. Tell it to the person; they sign in at Staff sign-in." i18n-hint="@@staff.firstPasswordHint" [error]="fieldError().password ?? ''">
              <!-- Hidden like every password; the administrator shows it to read it out (item 10). -->
              <input ccInput ccSecret #secret="ccSecret" type="password" name="password" autocomplete="new-password" spellcheck="false" [(ngModel)]="password">
              <button ccReveal [secret]="secret"></button>
            </cc-field>
            <fieldset>
              <legend class="text-sm font-semibold text-fg" i18n="@@staff.roleColumn">Role</legend>
              <div class="mt-1 flex flex-wrap gap-2">
                @for (option of roles; track option) {
                  <button ccChip type="button" [pressed]="role() === option" (click)="role.set(option)">{{ label(option) }}</button>
                }
              </div>
            </fieldset>
            @if (createRefused()) { <p role="alert" class="rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger md:col-span-2">{{ createRefused() }}</p> }
            <div class="md:col-span-2">
              <button ccButton type="submit" [disabled]="creating() || !complete()">@if (creating()) { <ng-container i18n="@@staff.adding">Adding</ng-container> } @else { <ng-container i18n="@@staff.addAccount">Add account</ng-container> }</button>
            </div>
          </form>
        }
      </cc-dialog>

      <cc-dialog heading="Reset password" i18n-heading="@@staff.resetPassword" [open]="!!resetting()" (closed)="closeReset()">
        @if (resetting(); as account) {
          <form (ngSubmit)="resetPassword(account)" novalidate class="mt-4 grid gap-5" data-reset-password>
            <p class="text-sm text-fg-muted" i18n="@@staff.resetLede">A new password for <strong class="font-semibold text-fg">{{ account.name }}</strong>. They are signed out everywhere and sign in with it at Staff sign-in.</p>
            @if (resetError()) { <p role="alert" class="rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ resetError() }}</p> }
            <input type="email" name="username" autocomplete="username" [value]="account.email" readonly hidden tabindex="-1" aria-hidden="true">
            <cc-field label="New password" i18n-label="@@field.newPassword" hint="8 characters or more. Tell it to the person." i18n-hint="@@staff.newPasswordHint" [error]="resetFieldError().password ?? ''">
              <input ccInput ccSecret #resetSecret="ccSecret" type="password" name="new-password" autocomplete="new-password" spellcheck="false" [ngModel]="newPassword()" (ngModelChange)="newPassword.set($event); clearMismatch()">
              <button ccReveal [secret]="resetSecret"></button>
            </cc-field>
            <cc-field label="Confirm password" i18n-label="@@field.confirmPassword" [error]="resetFieldError().confirm ?? ''">
              <input ccInput ccSecret #resetConfirm="ccSecret" type="password" name="confirm-password" autocomplete="new-password" spellcheck="false" [ngModel]="confirmPassword()" (ngModelChange)="confirmPassword.set($event); clearMismatch()">
              <button ccReveal [secret]="resetConfirm"></button>
            </cc-field>
            <div class="flex flex-wrap gap-3">
              <button ccButton type="submit" [disabled]="resetBusy() || newPassword() === ''">@if (resetBusy()) {<ng-container i18n="@@action.saving">Saving</ng-container>} @else {<ng-container i18n="@@staff.setPassword">Set password</ng-container>}</button>
              <button ccButton variant="quiet" type="button" (click)="closeReset()" [disabled]="resetBusy()" i18n="@@action.cancel">Cancel</button>
            </div>
          </form>
        }
      </cc-dialog>
    </main>
  `
})
export class StaffAccountsPageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly accounts = inject(AccountsApiService);
  readonly roles: readonly StaffRole[] = ['Manager', 'CounterStaff'];

  readonly staff = signal<StaffAccount[]>([]);
  readonly activeCount = computed(() => this.staff().filter(account => account.isActive).length);
  /** What the table shows, in its order (a list, not a day's: the file has no date). */
  readonly csv = computed(() => csvTable(csvFileName('staff-accounts'), STAFF_CSV, this.staff()));
  readonly loading = signal(false);
  /** The account whose change is running: its buttons are disabled meanwhile. */
  readonly busy = signal('');
  readonly message = signal('');
  readonly error = signal('');

  readonly name = signal('');
  readonly email = signal('');
  readonly password = signal('');
  readonly role = signal<StaffRole | null>(null);
  readonly adding = signal(false);
  readonly creating = signal(false);
  /** A refusal that belongs to no field, said in the dialog, over the page's banner. */
  readonly createRefused = signal('');
  readonly fieldError = signal<Partial<Record<Field, string>>>({});
  readonly complete = computed(() =>
    this.name().trim() !== '' && this.email().trim() !== '' && this.password() !== '' && this.role() !== null);

  constructor() { this.load(); }

  protected readonly roleTexts = ROLE_TEXTS;

  label(role: StaffRole): string {
    return STAFF_ROLE_LABEL[role];
  }

  deactivateNamed(name: string): string { return $localize`:@@staff.deactivateNamed:Deactivate ${name}:name:`; }

  reactivateNamed(name: string): string { return $localize`:@@staff.reactivateNamed:Reactivate ${name}:name:`; }

  resetNamed(name: string): string { return $localize`:@@staff.resetPasswordNamed:Reset password for ${name}:name:`; }

  /** The account whose password the dialog sets, or null while it is closed. */
  readonly resetting = signal<StaffAccount | null>(null);
  readonly newPassword = signal('');
  readonly confirmPassword = signal('');
  readonly resetBusy = signal(false);
  readonly resetError = signal('');
  readonly resetFieldError = signal<{ password?: string; confirm?: string }>({});

  openReset(account: StaffAccount): void {
    this.newPassword.set('');
    this.confirmPassword.set('');
    this.resetError.set('');
    this.resetFieldError.set({});
    this.resetting.set(account);
  }

  closeReset(): void {
    if (!this.resetBusy()) this.resetting.set(null);
  }

  /** A change to either password takes the mismatch away until the next submit. */
  clearMismatch(): void {
    if (this.resetFieldError().confirm) this.resetFieldError.update(errors => ({ ...errors, confirm: undefined }));
  }

  /**
   * Sets the new password (route 40). Its length is the API's (R15, under the field); an account no longer staff closes
   * the dialog and says so above the list, which is read again.
   */
  resetPassword(account: StaffAccount): void {
    if (this.resetBusy() || this.newPassword() === '') return;
    this.resetError.set('');
    if (this.confirmPassword() !== this.newPassword()) {
      this.resetFieldError.set({ confirm: PASSWORDS_DIFFER });
      return;
    }
    this.resetBusy.set(true);
    this.resetFieldError.set({});
    this.accounts.resetStaffPassword(account.id, { password: this.newPassword() }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.resetBusy.set(false);
        this.resetting.set(null);
        this.notify($localize`:@@staff.passwordReset:${account.name}:name: has a new password and is signed out. Tell it to them.`);
      },
      error: (error: unknown) => {
        this.resetBusy.set(false);
        const code = problemCode(error);
        const message = messageOf(error, $localize`:@@staff.resetFailed:The password could not be set. Try again.`);
        if (code.startsWith('Account.Password')) this.resetFieldError.set({ password: message });
        else if (code === 'Account.NotFound') {
          this.resetting.set(null);
          this.notify('', message);
          this.load();
        } else this.resetError.set(message);
      }
    });
  }

  otherRole(account: StaffAccount): StaffRole {
    return account.role === 'Manager' ? 'CounterStaff' : 'Manager';
  }

  load(): void {
    this.loading.set(true);
    this.accounts.getStaff().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: staff => { this.staff.set(staff); this.loading.set(false); },
      error: (error: unknown) => { this.loading.set(false); this.notify('', problemMessage(error, $localize`:@@staff.loadFailed:The staff accounts could not be loaded. Try again.`)); }
    });
  }

  /** Closed without adding: what was typed stays for the next time, but never the password. */
  closeAdd(): void {
    this.adding.set(false);
    this.password.set('');
  }

  create(): void {
    const role = this.role();
    if (this.creating() || !this.complete() || role === null) return;
    this.creating.set(true);
    this.createRefused.set('');
    this.notify('');
    this.fieldError.set({});
    this.accounts.createStaff({ name: this.name().trim(), email: this.email().trim(), password: this.password(), role }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: account => {
        this.creating.set(false);
        this.name.set('');
        this.email.set('');
        this.password.set('');
        this.role.set(null);
        this.adding.set(false);
        this.notify(ROLE_TEXTS[account.role].created(account.name));
        this.load();
      },
      error: (error: unknown) => {
        this.creating.set(false);
        const message = messageOf(error, $localize`:@@staff.addFailed:The account could not be added. Try again.`);
        const field = fieldOf(problemCode(error));
        if (field) this.fieldError.set({ [field]: message });
        else this.createRefused.set(message);
      }
    });
  }

  switchRole(account: StaffAccount): void {
    const role = this.otherRole(account);
    this.change(account, { role }, ROLE_TEXTS[role].switched(account.name));
  }

  setActive(account: StaffAccount, isActive: boolean): void {
    this.change(account, { isActive }, isActive
      ? $localize`:@@staff.reactivated:${account.name}:name: is active again and can sign in.`
      : $localize`:@@staff.deactivated.done:${account.name}:name: is deactivated and signed out. Reactivate the account to let them sign in again.`);
  }

  private change(account: StaffAccount, request: { role?: StaffRole; isActive?: boolean }, done: string): void {
    this.busy.set(account.id);
    this.notify('');
    this.accounts.updateStaff(account.id, request).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: updated => {
        this.busy.set('');
        this.staff.update(list => list.map(item => (item.id === updated.id ? updated : item)));
        this.notify(done);
      },
      error: (error: unknown) => {
        this.busy.set('');
        this.notify('', messageOf(error, $localize`:@@staff.changeFailed:The account could not be changed. Try again.`));
        this.load();
      }
    });
  }

  /** One banner at a time: a success clears the last error and an error the last success. */
  private notify(message: string, error = ''): void {
    this.message.set(message);
    this.error.set(error);
  }
}
