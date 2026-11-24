import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { CanteenApiService } from '../../core/api/canteen-api.service';
import { CartStore } from '../../core/state/cart.store';
import { CanteenDay, canteenDay, formatMenuDate } from '../../core/time/canteen-time';
import { IconComponent } from '../../shared/icon.component';
import { BrandComponent } from './brand.component';
import { NavItem, STUDENT_NAV } from './areas';

/**
 * The student's area (README §8.5): a top bar with the canteen's day and today's cutoff, the places as top navigation on
 * a desktop and as a bottom bar of four on a phone (My orders is reached from Me there). The day comes from the API
 * (D31); the API returns no current time, so the bar names the cutoff rather than counting down to it.
 */
@Component({
  selector: 'cc-student-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, IconComponent, BrandComponent],
  template: `
    <a href="#content" class="sr-only rounded bg-action px-4 py-3 text-on-action focus:not-sr-only focus:fixed focus:left-2 focus:top-2 focus:z-50">Skip to content</a>
    <header class="sticky top-0 z-30 border-b border-rim bg-surface">
      <div class="mx-auto flex h-14 max-w-[1560px] items-center gap-4 px-4 md:h-16 md:px-8 xl:gap-6 xl:px-12">
        <cc-brand />
        <nav aria-label="Student" class="hidden md:block">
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
        @if (day(); as canteen) {
          <p class="ml-auto flex items-center gap-2 text-sm text-fg-muted">
            <span class="hidden whitespace-nowrap font-display font-bold text-fg xl:inline">{{ todayLabel() }}</span>
            <span class="whitespace-nowrap rounded border px-2 py-0.5 font-semibold" [class]="canteen.todayClosed ? 'border-closed/40 bg-closed-soft text-closed' : 'border-ok/40 bg-ok-soft text-ok'">
              {{ canteen.todayClosed ? 'Today closed at ' + canteen.cutoff : 'Order today by ' + canteen.cutoff }}
            </span>
          </p>
        }
      </div>
    </header>

    <div id="content" tabindex="-1" class="pb-[calc(4rem+env(safe-area-inset-bottom))] outline-none md:pb-0"><router-outlet /></div>

    <nav aria-label="Student" class="fixed inset-x-0 bottom-0 z-30 border-t border-rim bg-surface pb-[env(safe-area-inset-bottom)] md:hidden">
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
  readonly cart = inject(CartStore);
  readonly phoneNav = STUDENT_NAV;
  readonly desktopNav: readonly NavItem[] = [...STUDENT_NAV.slice(0, 3), { path: '/orders', label: 'My orders', icon: 'list' }, STUDENT_NAV[3]];
  readonly day = signal<CanteenDay | null>(null);
  /** Read after "Ticket" by a screen reader; the badge itself is hidden from it. */
  readonly ticketCount = computed(() => `, ${this.cart.count()} ${this.cart.count() === 1 ? 'dish' : 'dishes'}`);
  readonly todayLabel = computed(() => this.day() ? `Today, ${formatMenuDate(this.day()!.today)}` : '');

  constructor() {
    // Only for the bar: when the settings fail, the pages show the error and the bar shows no day.
    inject(CanteenApiService).getSettings().subscribe({ next: settings => this.day.set(canteenDay(settings)), error: () => undefined });
  }
}
