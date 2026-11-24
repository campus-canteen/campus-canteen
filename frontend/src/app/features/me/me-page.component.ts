import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IconComponent } from '../../shared/icon.component';
import { AccountCardComponent } from '../shell/account-card.component';
import { ThemeSwitchComponent } from '../shell/theme-switch.component';

/** The student's Me: the account and Sign out, My orders (a phone's bottom bar has no room for it), and the theme. */
@Component({
  selector: 'cc-me-page',
  imports: [RouterLink, IconComponent, AccountCardComponent, ThemeSwitchComponent],
  template: `
    <main class="mx-auto max-w-2xl px-4 py-8 md:px-8 md:py-12">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">Me</h1>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="account-title">
        <h2 id="account-title" class="sr-only">Account</h2>
        <cc-account-card />
      </section>
      <a routerLink="/orders" class="mt-8 flex min-h-tap items-center gap-3 rounded-lg border border-rim bg-surface px-4 py-4 text-base font-semibold text-fg no-underline transition-colors duration-quick ease-out hover:bg-sunken">
        <cc-icon name="list" /><span class="flex-1">My orders</span><span class="text-sm font-normal text-fg-muted">Cancel until the cutoff</span>
      </a>
      <section class="mt-8 rounded-lg border border-rim bg-surface p-4" aria-labelledby="theme-title">
        <h2 id="theme-title" class="font-display text-xl font-bold text-fg">Theme</h2>
        <p class="mb-3 mt-1 text-sm text-fg-muted">Device follows your phone or computer's light or dark setting.</p>
        <cc-theme-switch />
      </section>
    </main>
  `
})
export class MePageComponent {}
