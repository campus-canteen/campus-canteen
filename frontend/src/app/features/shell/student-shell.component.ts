import { Component, DestroyRef, computed, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, merge, timer } from 'rxjs';
import { AllergenFilterStore } from '../../core/state/allergen-filter.store';
import { CartStore } from '../../core/state/cart.store';
import { CanteenClockStore } from '../../core/state/canteen-clock.store';
import { NOTIFICATIONS_REFRESH_MS, NotificationsStore } from '../../core/state/notifications.store';
import { formatMenuDate } from '../../core/time/canteen-time';
import { plural } from '../../core/state/plural';
import { IconComponent } from '../../shared/icon.component';
import { BrandComponent } from './brand.component';
import { NavItem, STUDENT_NAV } from './areas';
import { SkipLinkComponent } from './skip-link.component';

/**
 * The student's area (README §8.5): a top bar with the canteen's day and the countdown to today's cutoff, the places as
 * top navigation on a desktop and as a bottom bar of four on a phone (My orders is reached from Me there). The day, the
 * cutoff and the time left come from the API (D31, `CanteenClockStore`). Once per sign-in it reads the allergens the
 * student hides from the account, so the menu's filter follows the student across devices (D68, `AllergenFilterStore`).
 */
@Component({
  selector: 'cc-student-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, IconComponent, BrandComponent, SkipLinkComponent],
  template: `
    <cc-skip-link />
    <header class="sticky top-0 z-30 border-b border-rim bg-surface">
      <div class="mx-auto flex h-14 max-w-[1560px] items-center gap-4 px-4 md:h-16 md:px-8 xl:gap-6 xl:px-12">
        <cc-brand />
        <nav aria-label="Student" i18n-aria-label="@@shell.student.navLabel" class="hidden md:block">
          <ul class="flex items-center gap-1">
            @for (item of desktopNav; track item.path) {
              <li>
                <a [routerLink]="item.path" routerLinkActive="bg-sunken text-fg" [routerLinkActiveOptions]="{ exact: !!item.exact }" ariaCurrentWhenActive="page"
                  class="flex min-h-tap items-center gap-2 whitespace-nowrap rounded px-3 text-sm font-semibold text-fg-muted no-underline transition-colors duration-quick ease-out hover:bg-sunken hover:text-fg">
                  {{ item.label }}
                  @if (item.path === '/ticket' && cart.count()) {
                    <span aria-hidden="true" class="rounded-sm bg-action px-1.5 font-display text-sm font-bold text-on-action">{{ cart.count() }}</span><span class="sr-only">{{ ticketCount() }}</span>
                  }
                </a>
              </li>
            }
          </ul>
        </nav>
        <div class="ml-auto flex items-center gap-2">
        @if (clock.day(); as canteen) {
          <p class="flex items-center gap-2 text-sm text-fg-muted">
            <span class="hidden whitespace-nowrap font-display font-bold text-fg xl:inline">{{ todayLabel() }}</span>
            @if (canteen.todayClosed || !clock.countdown()) {
              <span class="whitespace-nowrap rounded border border-closed/40 bg-closed-soft px-2 py-0.5 font-semibold text-closed" i18n="@@shell.student.todayClosed">Today closed at {{ canteen.cutoff }}</span>
            } @else {
              <span role="timer" class="whitespace-nowrap rounded border border-ok/40 bg-ok-soft px-2 py-0.5 font-semibold text-ok" i18n="@@shell.student.countdown">
                <span class="hidden xl:inline">Order today by {{ canteen.cutoff }}, </span><span class="font-display">{{ clock.countdown() }}</span> left
              </span>
            }
          </p>
        }
        <a routerLink="/notifications" routerLinkActive="bg-sunken text-fg" ariaCurrentWhenActive="page" data-bell
          class="relative grid h-tap w-tap shrink-0 place-items-center rounded text-fg-muted no-underline transition-colors duration-quick ease-out hover:bg-sunken hover:text-fg">
          <cc-icon name="bell" />
          <span class="sr-only">{{ bellLabel() }}</span>
          @if (notifications.unread()) {
            <span aria-hidden="true" data-unread class="absolute right-0.5 top-1 grid h-5 min-w-5 place-items-center rounded-sm bg-action px-1 font-display text-sm font-bold leading-none text-on-action">{{ notifications.unread() }}</span>
          }
        </a>
        </div>
      </div>
    </header>
    <!-- What Add to cart, + or − just did, read out: here and not in the ticket, which is not shown beside the menu on a phone. -->
    <p class="sr-only" aria-live="polite" aria-atomic="true" data-cart-said>{{ cart.said() }}</p>

    <div id="content" tabindex="-1" class="pb-[calc(4rem+env(safe-area-inset-bottom))] outline-none md:pb-0"><router-outlet /></div>

    <nav aria-label="Student" i18n-aria-label="@@shell.student.navLabel" class="fixed inset-x-0 bottom-0 z-30 border-t border-rim bg-surface pb-[env(safe-area-inset-bottom)] md:hidden">
      <ul class="grid h-16 grid-cols-4">
        @for (item of phoneNav; track item.path) {
          <li>
            <a [routerLink]="item.path" routerLinkActive="text-fg [&>span:first-child]:bg-sunken" [routerLinkActiveOptions]="{ exact: !!item.exact }" ariaCurrentWhenActive="page"
              class="flex h-full flex-col items-center justify-center gap-0.5 text-sm font-semibold text-fg-muted no-underline">
              <span class="relative grid h-7 w-12 place-items-center rounded transition-colors duration-quick ease-out">
                <cc-icon [name]="item.icon" />
                @if (item.path === '/ticket' && cart.count()) {
                  <span aria-hidden="true" class="absolute -right-1 -top-1 grid h-5 min-w-5 place-items-center rounded-sm bg-action px-1 font-display text-sm font-bold leading-none text-on-action">{{ cart.count() }}</span>
                }
              </span>
              {{ item.label }}
              @if (item.path === '/ticket' && cart.count()) { <span class="sr-only">{{ ticketCount() }}</span> }
            </a>
          </li>
        }
      </ul>
    </nav>
  `
})
export class StudentShellComponent {
  private readonly destroyRef = inject(DestroyRef);
  readonly cart = inject(CartStore);
  readonly phoneNav = STUDENT_NAV;
  readonly desktopNav: readonly NavItem[] = [
    ...STUDENT_NAV.slice(0, 3),
    { path: '/orders', label: $localize`:@@nav.myOrders:My orders`, icon: 'list' },
    { path: '/wallet', label: $localize`:@@nav.wallet:Wallet`, icon: 'wallet' },
    STUDENT_NAV[3]
  ];
  readonly clock = inject(CanteenClockStore);
  readonly notifications = inject(NotificationsStore);
  /** The bell's name: "Notifications", and how many are unread (the badge is hidden from a screen reader). */
  readonly bellLabel = computed(() => {
    const count = this.notifications.unread();
    return count ? plural(count, {
      one: $localize`:@@shell.student.bell.one:Notifications, ${count}:count: unread`,
      few: $localize`:@@shell.student.bell.few:Notifications, ${count}:count: unread`,
      other: $localize`:@@shell.student.bell.other:Notifications, ${count}:count: unread`
    }) : $localize`:@@nav.notifications:Notifications`;
  });
  /** Read after "Ticket" by a screen reader; the badge itself is hidden from it. */
  readonly ticketCount = computed(() => {
    const count = this.cart.count();
    return plural(count, {
      one: $localize`:@@shell.student.ticketCount.one:, ${count}:count: dish`,
      few: $localize`:@@shell.student.ticketCount.few:, ${count}:count: dishes`,
      other: $localize`:@@shell.student.ticketCount.other:, ${count}:count: dishes`
    });
  });
  readonly todayLabel = computed(() => {
    const day = this.clock.day();
    return day ? $localize`:@@shell.student.todayLabel:Today, ${formatMenuDate(day.today)}:date:` : '';
  });

  constructor() {
    // Only for the bar: when the settings fail, the pages show the error and the bar shows no day.
    this.clock.load().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ error: () => undefined });
    inject(AllergenFilterStore).follow();
    // D70: the bell's count when the area opens, after every navigation and every minute while it stays open.
    const navigations = inject(Router).events.pipe(filter(event => event instanceof NavigationEnd));
    merge(timer(0, NOTIFICATIONS_REFRESH_MS), navigations).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.notifications.refresh());
  }
}
