import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IconComponent } from '../../shared/icon.component';
import { LanguageSwitchComponent } from '../../shared/ui/language-switch.component';
import { AccountCardComponent } from '../shell/account-card.component';
import { ChangePasswordComponent } from '../shell/change-password.component';
import { ThemeSwitchComponent } from '../shell/theme-switch.component';

/**
 * The student's Me: the account and Sign out, My orders and Wallet (a phone's bottom bar has no room for them), the password (R26,
 * PW3), the theme and the language (D57).
 */
@Component({
  selector: 'cc-me-page',
  imports: [RouterLink, IconComponent, AccountCardComponent, ChangePasswordComponent, ThemeSwitchComponent, LanguageSwitchComponent],
  template: `
    <main class="mx-auto max-w-2xl px-4 py-8 md:px-8 md:py-12">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl" i18n="@@me.title">Me</h1>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="account-title">
        <h2 id="account-title" class="sr-only" i18n="@@me.account">Account</h2>
        <cc-account-card />
      </section>
      <a routerLink="/orders" class="mt-8 flex min-h-tap items-center gap-3 rounded-lg border border-rim bg-surface px-4 py-4 text-base font-semibold text-fg no-underline transition-colors duration-quick ease-out hover:bg-sunken">
        <cc-icon name="list" /><span class="flex-1" i18n="@@nav.myOrders">My orders</span><span class="text-sm font-normal text-fg-muted" i18n="@@me.ordersHint">Cancel until the cutoff</span>
      </a>
      <a routerLink="/wallet" class="mt-3 flex min-h-tap items-center gap-3 rounded-lg border border-rim bg-surface px-4 py-4 text-base font-semibold text-fg no-underline transition-colors duration-quick ease-out hover:bg-sunken" data-wallet-link>
        <cc-icon name="wallet" /><span class="flex-1" i18n="@@nav.wallet">Wallet</span><span class="text-sm font-normal text-fg-muted" i18n="@@me.walletHint">Balance and history</span>
      </a>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="password-title">
        <h2 id="password-title" class="font-display text-xl font-bold text-fg" i18n="@@password.change">Change password</h2>
        <p class="mb-4 mt-1 text-sm text-fg-muted" i18n="@@me.passwordHint">Your other devices are signed out when it changes.</p>
        <cc-change-password />
      </section>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="theme-title">
        <h2 id="theme-title" class="font-display text-xl font-bold text-fg" i18n="@@shell.theme">Theme</h2>
        <p class="mb-3 mt-1 text-sm text-fg-muted" i18n="@@me.themeHint">Device follows your phone or computer's light or dark setting.</p>
        <cc-theme-switch />
      </section>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="language-title">
        <h2 id="language-title" class="font-display text-xl font-bold text-fg" i18n="@@language.title">Language</h2>
        <p class="mb-3 mt-1 text-sm text-fg-muted" i18n="@@language.hint">Changing the language reloads the page. Your ticket stays as it is.</p>
        <cc-language-switch />
      </section>
    </main>
  `
})
export class MePageComponent {}
