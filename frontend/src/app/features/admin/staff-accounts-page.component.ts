import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { StaffAccount, StaffRole } from '../../core/models/api.models';
import { ButtonComponent } from '../../shared/ui/button.component';
import { ChipComponent } from '../../shared/ui/chip.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';

type Field = 'name' | 'email' | 'password';

/** How each staff role reads on the page. */
export const STAFF_ROLE_LABEL: Readonly<Record<StaffRole, string>> = { Manager: 'Manager', CounterStaff: 'Counter staff' };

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
  'Account.EmailTaken': 'An account with this email already exists, a student’s or a staff member’s. Use another email.',
  'Account.NotFound': 'That account is not a staff account any more. The list below is up to date again.'
};

function messageOf(error: unknown, fallback: string): string {
  return PAGE_MESSAGES[problemCode(error)] ?? problemMessage(error, fallback);
}

/**
 * The administrator's one page (R18, UC-18): the canteen's staff accounts, active or not, with a form to add one, and
 * per account a role switch and deactivate or reactivate. Students and administrators are not listed: the API serves
 * only staff here. A change takes effect at the person's next request (their session ends), so no confirmation is asked
 * for: every change can be undone from the same row.
 */
@Component({
  selector: 'cc-staff-accounts-page',
  imports: [FormsModule, ButtonComponent, ChipComponent, FieldComponent, InputDirective],
  template: `
    <main class="mx-auto max-w-[1100px] px-4 py-6 md:px-8 md:py-10 xl:px-12">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">Staff accounts</h1>
      <p class="mt-3 max-w-[65ch] text-base text-fg-muted">The canteen manager and counter staff. A change applies at the person’s next step: a deactivated account is signed out and cannot sign in again until it is reactivated.</p>

      <div aria-live="polite">
        @if (message()) { <p role="status" class="mt-8 rounded border border-ok/40 bg-ok-soft p-4 text-sm font-semibold text-ok">{{ message() }}</p> }
        @if (error()) { <p role="alert" class="mt-8 rounded border border-danger/40 bg-danger-soft p-4 text-sm font-semibold text-danger">{{ error() }}</p> }
      </div>

      <section aria-labelledby="add-heading" class="mt-8 rounded-lg border border-rim bg-surface p-4 md:p-6">
        <h2 id="add-heading" class="font-display text-2xl font-bold text-fg">Add a staff account</h2>
        <form (ngSubmit)="create()" novalidate class="mt-5 grid gap-5 md:grid-cols-2">
          <cc-field label="Name" [error]="fieldError().name ?? ''">
            <input ccInput name="name" autocomplete="off" [(ngModel)]="name">
          </cc-field>
          <cc-field label="Email" [error]="fieldError().email ?? ''">
            <input ccInput type="email" name="email" autocomplete="off" spellcheck="false" [(ngModel)]="email">
          </cc-field>
          <cc-field label="First password" hint="8 characters or more. Tell it to the person; they sign in at Staff sign-in." [error]="fieldError().password ?? ''">
            <input ccInput type="text" name="password" autocomplete="new-password" spellcheck="false" [(ngModel)]="password">
          </cc-field>
          <fieldset>
            <legend class="text-sm font-semibold text-fg">Role</legend>
            <div class="mt-1 flex flex-wrap gap-2">
              @for (option of roles; track option) {
                <button ccChip type="button" [pressed]="role() === option" (click)="role.set(option)">{{ label(option) }}</button>
              }
            </div>
          </fieldset>
          <div class="md:col-span-2">
            <button ccButton type="submit" [disabled]="creating() || !complete()">{{ creating() ? 'Adding' : 'Add account' }}</button>
          </div>
        </form>
      </section>

      <section aria-labelledby="list-heading" class="mt-10">
        <h2 id="list-heading" class="font-display text-2xl font-bold text-fg">
          Accounts @if (staff().length) { <span class="font-normal text-fg-muted">({{ activeCount() }} active of {{ staff().length }})</span> }
        </h2>
        @if (loading() && !staff().length) {
          <p class="mt-4 text-sm text-fg-muted">Loading the staff accounts.</p>
        } @else if (!staff().length && !error()) {
          <div class="mt-4 rounded border border-dashed border-rim-strong p-10 text-center">
            <p class="font-display text-xl font-bold text-fg">No staff accounts yet.</p>
            <p class="mt-1 text-sm text-fg-muted">Add the canteen manager and the counter staff above.</p>
          </div>
        } @else {
          <!-- A table from 1280 px; below, each row is a card with its labels (no sideways scrolling on a phone). -->
          <table class="mt-4 block w-full xl:table xl:border-collapse" aria-labelledby="list-heading">
            <thead class="hidden xl:table-header-group">
              <tr class="border-b border-rim-strong text-left text-sm text-fg-muted">
                <th scope="col" class="py-2 pr-6 font-semibold">Account</th>
                <th scope="col" class="py-2 pr-6 font-semibold">Role</th>
                <th scope="col" class="py-2 pr-6 font-semibold">Status</th>
                <th scope="col" class="py-2 text-right font-semibold">Change</th>
              </tr>
            </thead>
            <tbody class="grid gap-3 md:grid-cols-2 xl:table-row-group">
              @for (account of staff(); track account.id) {
                <tr class="flex flex-col rounded border border-rim bg-surface p-4 xl:table-row xl:rounded-none xl:border-0 xl:border-b xl:bg-transparent xl:p-0"
                    [class.text-fg-muted]="!account.isActive">
                  <td class="block xl:table-cell xl:py-3 xl:pr-6">
                    <span class="block font-semibold" [class.text-fg]="account.isActive">{{ account.name }}</span>
                    <span class="block break-all text-sm">{{ account.email }}</span>
                  </td>
                  <td class="mt-3 flex items-center justify-between gap-4 text-sm xl:mt-0 xl:table-cell xl:whitespace-nowrap xl:py-3 xl:pr-6">
                    <span class="text-fg-muted xl:hidden">Role</span> {{ label(account.role) }}
                  </td>
                  <td class="mt-1 flex items-center justify-between gap-4 text-sm xl:mt-0 xl:table-cell xl:whitespace-nowrap xl:py-3 xl:pr-6">
                    <span class="text-fg-muted xl:hidden">Status</span>
                    @if (account.isActive) {
                      <span class="rounded border border-ok/40 bg-ok-soft px-2 py-0.5 font-semibold text-ok">Active</span>
                    } @else {
                      <span class="rounded border border-rim-strong bg-sunken px-2 py-0.5 font-semibold text-fg-muted">Deactivated</span>
                    }
                  </td>
                  <td class="mt-auto block pt-4 xl:table-cell xl:w-px xl:whitespace-nowrap xl:py-3">
                    <div class="flex flex-wrap gap-2 xl:flex-nowrap xl:justify-end">
                      <button ccButton variant="secondary" type="button" [disabled]="busy() === account.id" (click)="switchRole(account)"
                              [attr.aria-label]="'Make ' + account.name + ' ' + label(otherRole(account)).toLowerCase()">Make {{ label(otherRole(account)).toLowerCase() }}</button>
                      @if (account.isActive) {
                        <button ccButton variant="danger" type="button" [disabled]="busy() === account.id" (click)="setActive(account, false)"
                                [attr.aria-label]="'Deactivate ' + account.name">Deactivate</button>
                      } @else {
                        <button ccButton variant="secondary" type="button" [disabled]="busy() === account.id" (click)="setActive(account, true)"
                                [attr.aria-label]="'Reactivate ' + account.name">Reactivate</button>
                      }
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        }
      </section>
    </main>
  `
})
export class StaffAccountsPageComponent {
  private readonly accounts = inject(AccountsApiService);
  readonly roles: readonly StaffRole[] = ['Manager', 'CounterStaff'];

  readonly staff = signal<StaffAccount[]>([]);
  readonly activeCount = computed(() => this.staff().filter(account => account.isActive).length);
  readonly loading = signal(false);
  /** The account whose change is running: its buttons are disabled meanwhile. */
  readonly busy = signal('');
  readonly message = signal('');
  readonly error = signal('');

  readonly name = signal('');
  readonly email = signal('');
  readonly password = signal('');
  readonly role = signal<StaffRole | null>(null);
  readonly creating = signal(false);
  readonly fieldError = signal<Partial<Record<Field, string>>>({});
  readonly complete = computed(() =>
    this.name().trim() !== '' && this.email().trim() !== '' && this.password() !== '' && this.role() !== null);

  constructor() { this.load(); }

  label(role: StaffRole): string {
    return STAFF_ROLE_LABEL[role];
  }

  otherRole(account: StaffAccount): StaffRole {
    return account.role === 'Manager' ? 'CounterStaff' : 'Manager';
  }

  load(): void {
    this.loading.set(true);
    this.accounts.getStaff().subscribe({
      next: staff => { this.staff.set(staff); this.loading.set(false); },
      error: (error: unknown) => { this.loading.set(false); this.notify('', problemMessage(error, 'The staff accounts could not be loaded. Try again.')); }
    });
  }

  create(): void {
    const role = this.role();
    if (this.creating() || !this.complete() || role === null) return;
    this.creating.set(true);
    this.notify('');
    this.fieldError.set({});
    this.accounts.createStaff({ name: this.name().trim(), email: this.email().trim(), password: this.password(), role }).subscribe({
      next: account => {
        this.creating.set(false);
        this.name.set('');
        this.email.set('');
        this.password.set('');
        this.role.set(null);
        this.notify(`${account.name} can now sign in at Staff sign-in as ${this.label(account.role).toLowerCase()}.`);
        this.load();
      },
      error: (error: unknown) => {
        this.creating.set(false);
        const message = messageOf(error, 'The account could not be added. Try again.');
        const field = fieldOf(problemCode(error));
        if (field) this.fieldError.set({ [field]: message });
        else this.notify('', message);
      }
    });
  }

  switchRole(account: StaffAccount): void {
    const role = this.otherRole(account);
    this.change(account, { role }, `${account.name} is now ${this.label(role).toLowerCase()}. They sign in again to continue.`);
  }

  setActive(account: StaffAccount, isActive: boolean): void {
    this.change(account, { isActive }, isActive
      ? `${account.name} is active again and can sign in.`
      : `${account.name} is deactivated and signed out. Reactivate the account to let them sign in again.`);
  }

  private change(account: StaffAccount, request: { role?: StaffRole; isActive?: boolean }, done: string): void {
    this.busy.set(account.id);
    this.notify('');
    this.accounts.updateStaff(account.id, request).subscribe({
      next: updated => {
        this.busy.set('');
        this.staff.update(list => list.map(item => (item.id === updated.id ? updated : item)));
        this.notify(done);
      },
      error: (error: unknown) => {
        this.busy.set('');
        this.notify('', messageOf(error, 'The account could not be changed. Try again.'));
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
