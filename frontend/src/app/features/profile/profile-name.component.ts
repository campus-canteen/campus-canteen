import { Component, DestroyRef, effect, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { Profile } from '../../core/models/api.models';
import { SessionStore } from '../../core/state/session.store';
import { ButtonComponent } from '../../shared/ui/button.component';
import { FieldComponent, InputDirective } from '../../shared/ui/field.component';

/**
 * The account's display name and email (D68, R36), in Me and on the staff profile: the name can change (route 50 with
 * `name` only), the email cannot (D53), so it is shown as text. The length limit is the API's: its detail shows under
 * the field. A saved name reaches the account card and the rail at once (`SessionStore.renamed`).
 */
@Component({
  selector: 'cc-profile-name',
  imports: [FormsModule, ButtonComponent, FieldComponent, InputDirective],
  template: `
    <p class="text-sm text-fg-muted"><span class="font-semibold text-fg" i18n="@@field.email">Email</span>&ngsp;<span class="break-all" data-profile-email>{{ profile().email }}</span></p>
    <p class="mt-1 text-sm text-fg-muted" i18n="@@profile.emailFixed">Your email is how you sign in, so it cannot change.</p>
    <form (ngSubmit)="save()" novalidate class="mt-4" data-profile-name>
      <div class="flex flex-col gap-3 sm:flex-row sm:items-start">
        <cc-field class="min-w-0 sm:flex-1" label="Name" i18n-label="@@field.name" [error]="fieldError()">
          <input ccInput name="name" autocomplete="name" [ngModel]="name()" (ngModelChange)="name.set($event); fieldError.set('')">
        </cc-field>
        <!-- On the field's own line: 1.5 rem is the label over it. -->
        <button ccButton type="submit" class="self-start sm:mt-6" [disabled]="saving() || name().trim() === '' || name().trim() === profile().name">
          @if (saving()) { <ng-container i18n="@@action.saving">Saving</ng-container> } @else { <ng-container i18n="@@profile.saveName">Save name</ng-container> }
        </button>
      </div>
      <div aria-live="polite">
        @if (message()) { <p role="status" class="mt-3 text-sm font-semibold text-ok">{{ message() }}</p> }
        @if (error()) { <p role="alert" class="mt-3 text-sm font-semibold text-danger">{{ error() }}</p> }
      </div>
    </form>
  `,
  host: { class: 'block' }
})
export class ProfileNameComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly accounts = inject(AccountsApiService);
  private readonly session = inject(SessionStore);
  readonly profile = input.required<Profile>();
  readonly saved = output<Profile>();
  readonly name = signal('');
  readonly saving = signal(false);
  readonly fieldError = signal('');
  readonly message = signal('');
  readonly error = signal('');

  constructor() {
    // The field starts from the profile the page read, and follows it when the page reads it again.
    effect(() => this.name.set(this.profile().name));
  }

  save(): void {
    const name = this.name().trim();
    if (this.saving() || name === '' || name === this.profile().name) return;
    this.saving.set(true);
    this.message.set('');
    this.error.set('');
    this.accounts.updateProfile({ name }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: profile => {
        this.saving.set(false);
        this.session.renamed(profile.name);
        this.message.set($localize`:@@profile.nameSaved:Your name is saved.`);
        this.saved.emit(profile);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        const message = problemMessage(error, $localize`:@@profile.nameFailed:Your name could not be saved. Try again.`);
        if (problemCode(error).startsWith('Account.Name')) this.fieldError.set(message);
        else this.error.set(message);
      }
    });
  }
}
