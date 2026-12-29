import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { problemMessage } from '../../core/api/api-error';
import { Profile } from '../../core/models/api.models';
import { AllergenFilterStore } from '../../core/state/allergen-filter.store';
import { IconComponent } from '../../shared/icon.component';
import { LanguageSwitchComponent } from '../../shared/ui/language-switch.component';
import { AllergenFilterComponent } from '../menu/allergen-filter.component';
import { ProfileNameComponent } from '../profile/profile-name.component';
import { emailLanguageText } from '../profile/email-language';
import { AccountCardComponent } from '../shell/account-card.component';
import { ChangePasswordComponent } from '../shell/change-password.component';
import { SessionsComponent } from '../profile/sessions.component';
import { ThemeSwitchComponent } from '../shell/theme-switch.component';
import { DeleteAccountComponent } from './delete-account.component';
import { EmailNotificationsComponent } from './email-notifications.component';
import { FavouriteDishesComponent } from './favourite-dishes.component';
import { MyDataComponent } from './my-data.component';

/**
 * The student's Me, the profile (D68): the account and Sign out, My orders, Wallet and Spending (a phone's bottom bar has
 * no room for them), the name (R36), the allergens hidden on the menu (the menu's own filter, saved to the account by
 * `AllergenFilterStore`), the dishes starred on the menu (R43), the password (R26, PW3), the theme, the language (D57; the switch saves it to the account,
 * and a line says which language the emails come in), the notifications also sent by email (R40, D70), *Download my
 * data* and *Delete my account* (R37).
 */
@Component({
  selector: 'cc-me-page',
  imports: [
    RouterLink, IconComponent, AccountCardComponent, ChangePasswordComponent, ThemeSwitchComponent, LanguageSwitchComponent, ProfileNameComponent,
    AllergenFilterComponent, MyDataComponent, DeleteAccountComponent, EmailNotificationsComponent, FavouriteDishesComponent,
    SessionsComponent
  ],
  template: `
    <main class="mx-auto max-w-4xl px-4 py-6 md:px-8 md:py-8">
      <h1 class="font-display text-page font-bold text-fg" i18n="@@me.title">Me</h1>
      <div class="mt-6 divide-y divide-rim rounded-lg border border-rim bg-surface">
        <section class="p-4 lg:p-5 md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-8" aria-labelledby="account-title">
          <div>
            <h2 id="account-title" class="font-display text-section font-bold text-fg" i18n="@@me.account">Account</h2>
          </div>
          <div class="mt-3 min-w-0 md:mt-0">
            <cc-account-card />
          </div>
        </section>
        <section class="p-4 lg:p-5 md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-8" aria-labelledby="profile-title">
          <div>
            <h2 id="profile-title" class="font-display text-section font-bold text-fg" i18n="@@me.nameTitle">Name and email</h2>
          </div>
          <div class="mt-3 min-w-0 md:mt-0">
            @if (profile(); as current) {
              <cc-profile-name [profile]="current" (saved)="profile.set($event)" />
            } @else if (loadError()) {
              <p role="alert" class="text-sm font-semibold text-danger">{{ loadError() }}</p>
            } @else {
              <p class="text-sm text-fg-muted" i18n="@@profile.loading">Loading your profile.</p>
            }
          </div>
        </section>
      </div>
      <div class="mt-6 divide-y divide-rim rounded-lg border border-rim bg-surface">
        <a routerLink="/orders" class="flex min-h-tap items-center gap-3 px-4 py-2.5 lg:px-5 text-sm font-semibold text-fg no-underline transition-colors duration-quick ease-out hover:bg-sunken">
          <cc-icon name="list" /><span class="flex-1" i18n="@@nav.myOrders">My orders</span><span class="text-sm font-normal text-fg-muted" i18n="@@me.ordersHint">Cancel until the cutoff</span>
        </a>
        <a routerLink="/wallet" class="flex min-h-tap items-center gap-3 px-4 py-2.5 lg:px-5 text-sm font-semibold text-fg no-underline transition-colors duration-quick ease-out hover:bg-sunken" data-wallet-link>
          <cc-icon name="wallet" /><span class="flex-1" i18n="@@nav.wallet">Wallet</span><span class="text-sm font-normal text-fg-muted" i18n="@@me.walletHint">Balance and history</span>
        </a>
        <!-- Its name and hint never hold another row's name: the tests find a row by a part of its name. -->
        <a routerLink="/spending" class="flex min-h-tap items-center gap-3 px-4 py-2.5 lg:px-5 text-sm font-semibold text-fg no-underline transition-colors duration-quick ease-out hover:bg-sunken" data-spending-link>
          <cc-icon name="chart" /><span class="flex-1" i18n="@@spending.title">Spending</span><span class="text-sm font-normal text-fg-muted" i18n="@@me.spendingHint">By month and by dish</span>
        </a>
      </div>
      <div class="mt-6 divide-y divide-rim rounded-lg border border-rim bg-surface">
        <section class="p-4 lg:p-5 md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-8" aria-labelledby="allergens-title" data-me-allergens>
          <div>
            <h2 id="allergens-title" class="font-display text-section font-bold text-fg" i18n="@@me.allergens.title">Allergens</h2>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@me.allergens.hint">Saved to your account: the menu hides the same dishes on every device.</p>
          </div>
          <div class="mt-3 min-w-0 md:mt-0">
            <cc-allergen-filter [framed]="false" [avoided]="allergens.avoided()" (toggleAllergen)="allergens.toggle($event)" />
            <div aria-live="polite">
              @if (allergens.syncFailed()) { <p role="alert" class="mt-2 text-sm font-semibold text-danger" i18n="@@me.allergens.notSaved">Your choice could not be saved to your account. It still applies on this device.</p> }
            </div>
          </div>
        </section>
        <section class="p-4 lg:p-5 md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-8" aria-labelledby="favourites-title" data-me-favourites>
          <div>
            <h2 id="favourites-title" class="font-display text-section font-bold text-fg" i18n="@@favourites.title">Favourite dishes</h2>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@favourites.hint">The menu shows them first in their group.</p>
          </div>
          <div class="mt-3 min-w-0 md:mt-0">
            <cc-favourite-dishes />
          </div>
        </section>
        <section class="p-4 lg:p-5 md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-8" aria-labelledby="emails-title" data-me-emails>
          <div>
            <h2 id="emails-title" class="font-display text-section font-bold text-fg" i18n="@@emails.title">Email notifications</h2>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@emails.hint">Every notification shows under the bell. Choose which ones also come by email.</p>
          </div>
          <div class="mt-3 min-w-0 md:mt-0">
            @if (profile(); as current) {
              <cc-email-notifications [profile]="current" (saved)="profile.set($event)" />
            }
          </div>
        </section>
      </div>
      <div class="mt-6 divide-y divide-rim rounded-lg border border-rim bg-surface">
        <section class="p-4 lg:p-5 md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-8" aria-labelledby="password-title">
          <div>
            <h2 id="password-title" class="font-display text-section font-bold text-fg" i18n="@@password.change">Change password</h2>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@me.passwordHint">Your other devices are signed out when it changes.</p>
          </div>
          <div class="mt-3 min-w-0 md:mt-0">
            <cc-change-password />
          </div>
        </section>
        <section class="p-4 lg:p-5 md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-8" aria-labelledby="sessions-title" data-sessions-section>
          <div>
            <h2 id="sessions-title" class="font-display text-section font-bold text-fg" i18n="@@sessions.title">Where you are signed in</h2>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@sessions.hint">Sign out a device you no longer use, or every device at once.</p>
          </div>
          <div class="mt-3 min-w-0 md:mt-0">
            <cc-sessions />
          </div>
        </section>
      </div>
      <div class="mt-6 divide-y divide-rim rounded-lg border border-rim bg-surface">
        <section class="p-4 lg:p-5 md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-8" aria-labelledby="theme-title">
          <div>
            <h2 id="theme-title" class="font-display text-section font-bold text-fg" i18n="@@shell.theme">Theme</h2>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@me.themeHint">Device follows your phone or computer's light or dark setting.</p>
          </div>
          <div class="mt-3 min-w-0 md:mt-0">
            <cc-theme-switch />
          </div>
        </section>
        <section class="p-4 lg:p-5 md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-8" aria-labelledby="language-title">
          <div>
            <h2 id="language-title" class="font-display text-section font-bold text-fg" i18n="@@language.title">Language</h2>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@language.hint">Changing the language reloads the page. Your ticket stays as it is.</p>
          </div>
          <div class="mt-3 min-w-0 md:mt-0">
            <cc-language-switch (saved)="profile.set($event)" />
            @if (emailLanguage()) { <p class="mt-3 text-sm text-fg-muted" data-email-language>{{ emailLanguage() }}</p> }
          </div>
        </section>
      </div>
      <div class="mt-6 divide-y divide-rim rounded-lg border border-rim bg-surface">
        <section class="p-4 lg:p-5 md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-8" aria-labelledby="data-title">
          <div>
            <h2 id="data-title" class="font-display text-section font-bold text-fg" i18n="@@me.data.title">Your data</h2>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@me.data.hint">One file with your account, orders, ratings, ticket and wallet.</p>
          </div>
          <div class="mt-3 min-w-0 md:mt-0">
            <cc-my-data />
          </div>
        </section>
        <section class="p-4 lg:p-5 md:grid md:grid-cols-[15rem_minmax(0,1fr)] md:gap-8" aria-labelledby="delete-title">
          <div>
            <h2 id="delete-title" class="font-display text-section font-bold text-fg" i18n="@@me.delete.title">Delete your account</h2>
            <p class="mt-1 text-sm text-fg-muted" i18n="@@me.delete.hint">First cancel or collect any order still to collect, and ask the counter staff to pay out your wallet.</p>
          </div>
          <div class="mt-3 min-w-0 md:mt-0">
            <cc-delete-account [email]="profile()?.email ?? ''" />
          </div>
        </section>
      </div>
    </main>
  `
})
export class MePageComponent {
  private readonly destroyRef = inject(DestroyRef);
  private readonly accounts = inject(AccountsApiService);
  readonly allergens = inject(AllergenFilterStore);
  readonly profile = signal<Profile | null>(null);
  readonly loadError = signal('');
  readonly emailLanguage = computed(() => emailLanguageText(this.profile()));

  constructor() {
    this.accounts.getProfile().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: profile => this.profile.set(profile),
      error: (error: unknown) => this.loadError.set(problemMessage(error, $localize`:@@profile.loadFailed:Your profile could not be loaded. Try again.`))
    });
  }
}
