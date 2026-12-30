import { Component, DestroyRef, effect, inject, input, output, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, concatMap, map, of } from 'rxjs';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { problemMessage } from '../../core/api/api-error';
import { NOTIFICATION_KINDS, NotificationKind, Profile } from '../../core/models/api.models';

/** Each kind as the student chooses it (R40), written per kind, in the API's order. */
export const EMAIL_KIND_LABEL: Readonly<Record<NotificationKind, string>> = {
  DishBack: $localize`:@@emails.kind.dishBack:A dish I wait for is back`,
  CutoffReminder: $localize`:@@emails.kind.reminder:My saved cart is not ordered as the cutoff nears`,
  TopUpCredited: $localize`:@@emails.kind.topUp:A card top-up is in my wallet`,
  CounterTopUp: $localize`:@@emails.kind.counterTopUp:The counter added cash to my wallet`,
  CounterPayOut: $localize`:@@emails.kind.counterPayOut:The counter paid my balance out`,
  NoShowRecorded: $localize`:@@emails.kind.noShow:An order of mine was not picked up`
};

/**
 * Which notifications also come by email (D70, R40), off by default: one checkbox per kind. Each change saves the whole
 * choice through route 50 (`emailNotifications` only), one save after another, so the last change is the last saved and
 * a checkbox never waits disabled; a refusal says so and the choice shown stays the student's. Output `saved` with the
 * profile the API wrote back.
 */
@Component({
  selector: 'cc-email-notifications',
  template: `
    <fieldset>
      <legend class="sr-only" i18n="@@emails.legend">Also by email</legend>
      <ul class="grid gap-1">
        @for (kind of kinds; track kind) {
          <li>
            <label class="flex min-h-tap cursor-pointer items-center -mx-2 gap-3 rounded px-2 text-sm text-fg hover:bg-sunken" [attr.data-email-kind]="kind">
              <input type="checkbox" class="h-4 w-4 shrink-0 accent-action" [checked]="chosen().includes(kind)" (change)="toggle(kind)" />
              {{ labels[kind] }}
            </label>
          </li>
        }
      </ul>
    </fieldset>
    <div aria-live="polite">
      @if (error()) { <p role="alert" class="mt-2 text-sm font-semibold text-danger" data-emails-error>{{ error() }}</p> }
    </div>
  `
})
export class EmailNotificationsComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly accounts = inject(AccountsApiService);
  private readonly saves = new Subject<NotificationKind[]>();
  readonly profile = input.required<Profile>();
  readonly saved = output<Profile>();
  readonly kinds = NOTIFICATION_KINDS;
  readonly labels = EMAIL_KIND_LABEL;
  readonly chosen = signal<readonly NotificationKind[]>([]);
  readonly error = signal('');
  private touched = false;

  constructor() {
    // The account's choice when the profile first arrives; after that the student's own clicks are what shows, so a
    // save's answer never undoes a later click still waiting to be saved.
    effect(() => {
      const choice = this.profile().emailNotifications;
      untracked(() => { if (!this.touched) this.chosen.set(choice); });
    });
    this.saves.pipe(
      concatMap(kinds => this.accounts.updateProfile({ emailNotifications: kinds }).pipe(
        map(profile => ({ profile, error: '' })),
        catchError((error: unknown) => of({ profile: null, error: problemMessage(error, $localize`:@@emails.notSaved:Your choice could not be saved. Please try again.`) })))),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(({ profile, error }) => {
      this.error.set(error);
      if (profile) this.saved.emit(profile);
    });
  }

  toggle(kind: NotificationKind): void {
    this.touched = true;
    const current = this.chosen();
    const next = current.includes(kind) ? current.filter(each => each !== kind) : NOTIFICATION_KINDS.filter(each => each === kind || current.includes(each));
    this.chosen.set(next);
    this.saves.next([...next]);
  }
}
