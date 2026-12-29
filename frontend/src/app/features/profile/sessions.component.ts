import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { forkJoin, switchMap } from 'rxjs';
import { problemCode, problemMessage } from '../../core/api/api-error';
import { SessionsApiService } from '../../core/api/sessions-api.service';
import { SIGN_IN_PAGE_OF, SIGN_IN_PATH } from '../../core/auth/access';
import { SignInSession } from '../../core/models/api.models';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { CartStore } from '../../core/state/cart.store';
import { SessionStore } from '../../core/state/session.store';
import { formatInstant } from '../../core/time/canteen-time';
import { ButtonComponent } from '../../shared/ui/button.component';
import { focusWhenRendered } from '../../shared/ui/focus';
import { TableComponent, TableFrameComponent } from '../../shared/ui/table.component';

/** Words that hold a device's name, written whole per language; the visible word first in a name (2.5.3). */
export const SESSION_WORDS = {
  unknownDevice: $localize`:@@sessions.unknownDevice:Unknown device`,
  signOutOf: (device: string) => $localize`:@@sessions.signOutOf:Sign out ${device}:device:`
};

/**
 * The account's open sessions (R44, D78, route 64) in Me and the staff profile: each device with when it signed in and
 * was last active, this one marked, every other with *Sign out* (route 65); and *Sign out everywhere* (route 66), which
 * ends this session too and opens the role's sign-in page.
 */
@Component({
  selector: 'cc-sessions',
  imports: [ButtonComponent, TableComponent, TableFrameComponent],
  template: `
    @if (loading()) {
      <p class="text-sm text-fg-muted" i18n="@@sessions.loading">Loading where you are signed in.</p>
    } @else if (loadError()) {
      <p role="alert" class="text-sm font-semibold text-danger">{{ loadError() }}</p>
    } @else {
      <cc-table-frame label="Where you are signed in" i18n-label="@@sessions.title">
        <table ccTable [stickyFirst]="true" data-sessions>
          <thead>
            <tr>
              <th scope="col" i18n="@@sessions.device">Device</th>
              <th scope="col" i18n="@@sessions.lastActive">Last active</th>
              <th scope="col" class="w-px"><span class="sr-only" i18n="@@orders.actions">Actions</span></th>
            </tr>
          </thead>
          <tbody>
            @for (session of items(); track session.id) {
              <tr [attr.data-session]="session.id">
                <td>
                  <span class="block font-semibold text-fg">{{ deviceOf(session) }}</span>
                  <span class="block text-sm text-fg-muted">
                    <ng-container i18n="@@sessions.signedIn">Signed in {{ instant(session.signedInAtUtc) }}</ng-container>
                  </span>
                </td>
                <td class="whitespace-nowrap font-display">
                  @if (session.current) {
                    <span class="bg-sunken px-2 py-0.5 font-sans text-sm font-semibold text-fg" data-current i18n="@@sessions.thisDevice">This device</span>
                  } @else {
                    {{ instant(session.lastSeenAtUtc) }}
                  }
                </td>
                <td class="w-px">
                  @if (!session.current) {
                    <button ccButton size="sm" variant="quiet" type="button" class="whitespace-nowrap aria-disabled:text-fg-muted"
                      [attr.aria-disabled]="busy() === session.id || null" [attr.aria-label]="words.signOutOf(deviceOf(session))"
                      (click)="end(session)" data-end i18n="@@sessions.signOut">Sign out</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      </cc-table-frame>
      <div class="mt-4">
        <button ccButton variant="secondary" type="button" [disabled]="leaving()" (click)="signOutEverywhere()" data-everywhere>
          @if (leaving()) {
            <ng-container i18n="@@sessions.everywhereLeaving">Signing out…</ng-container>
          } @else {
            <ng-container i18n="@@sessions.everywhere">Sign out everywhere</ng-container>
          }
        </button>
      </div>
    }
    <div aria-live="polite">
      @if (error()) { <p role="alert" class="mt-3 text-sm font-semibold text-danger" data-sessions-error>{{ error() }}</p> }
    </div>
  `,
  host: { class: 'block' }
})
export class SessionsComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly api = inject(SessionsApiService);
  private readonly clock = inject(CanteenClockStore);
  private readonly cart = inject(CartStore);
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);
  private readonly focus = focusWhenRendered();
  readonly words = SESSION_WORDS;
  readonly items = signal<SignInSession[]>([]);
  readonly loading = signal(true);
  readonly loadError = signal('');
  readonly error = signal('');
  /** The session whose ending is on its way. */
  readonly busy = signal<string | null>(null);
  readonly leaving = signal(false);

  constructor() {
    forkJoin({ settings: this.clock.load(), sessions: this.api.getMine() }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: ({ sessions }) => {
        this.items.set(sessions.sessions);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.loadError.set(problemMessage(error, $localize`:@@sessions.loadFailed:Where you are signed in could not be loaded. Try again.`));
      }
    });
  }

  deviceOf(session: SignInSession): string {
    return session.device ?? SESSION_WORDS.unknownDevice;
  }

  instant(utc: string): string {
    return formatInstant(utc, this.clock.settings()?.timeZone ?? 'UTC');
  }

  /** Signs that device out; its row goes and the focus moves to the next *Sign out*, or to *Sign out everywhere*. */
  end(session: SignInSession): void {
    if (this.busy()) return;
    this.busy.set(session.id);
    this.error.set('');
    this.api.end(session.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => this.removed(session),
      error: (error: unknown) => {
        // Already ended (signed out there, or idle): its row goes too, with the API's reason.
        if (problemCode(error) === 'Session.NotFound') this.removed(session);
        this.busy.set(null);
        this.error.set(problemMessage(error, $localize`:@@sessions.endFailed:That device could not be signed out. Try again.`));
      }
    });
  }

  /** Every session ends, this one too: a cart change still waiting is saved first (D60), then the role's sign-in page. */
  signOutEverywhere(): void {
    const role = this.session.account()?.role ?? 'Student';
    this.leaving.set(true);
    this.error.set('');
    this.cart.saveNow().pipe(switchMap(() => this.api.signOutEverywhere()), takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.session.ended();
        void this.router.navigate([SIGN_IN_PATH[SIGN_IN_PAGE_OF[role]]], { queryParams: { reason: 'everywhere' } });
      },
      error: (error: unknown) => {
        this.leaving.set(false);
        this.error.set(problemMessage(error, $localize`:@@sessions.everywhereFailed:You could not be signed out everywhere. Try again.`));
      }
    });
  }

  private removed(session: SignInSession): void {
    this.busy.set(null);
    const list = this.items();
    const index = list.findIndex(item => item.id === session.id);
    const rest = list.filter(item => item.id !== session.id);
    const next = rest.slice(index).find(item => !item.current) ?? rest.slice(0, index).reverse().find(item => !item.current);
    this.items.set(rest);
    this.focus(next ? `[data-session="${next.id}"] [data-end]` : '[data-everywhere]');
  }
}
