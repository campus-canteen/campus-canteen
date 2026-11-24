import { Component, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { IconComponent } from '../../shared/icon.component';
import { AreaSwitchComponent } from './area-switch.component';
import { BrandComponent } from './brand.component';
import { ThemeSwitchComponent } from './theme-switch.component';
import { STAFF_AREAS, StaffArea } from './areas';

/**
 * The staff areas' shell (manager, counter staff, administrator; the area comes from the route's data): a side rail on a
 * wide screen; below that, a top bar whose Menu button opens the rail over the page, and a navigation, Escape or a tap
 * beside the rail closes it.
 * The rail's foot holds the theme and the temporary area switch (until the sign-in pages).
 */
@Component({
  selector: 'cc-staff-shell',
  host: { '(document:keydown.escape)': 'open.set(false)' },
  imports: [RouterOutlet, RouterLink, RouterLinkActive, IconComponent, AreaSwitchComponent, BrandComponent, ThemeSwitchComponent],
  template: `
    <a href="#content" class="sr-only rounded bg-action px-4 py-3 text-on-action focus:not-sr-only focus:fixed focus:left-2 focus:top-2 focus:z-50">Skip to content</a>
    <header class="sticky top-0 z-30 flex h-14 items-center gap-3 border-b border-rim bg-surface px-4 lg:hidden">
      <button (click)="open.set(!open())" [attr.aria-expanded]="open()" aria-controls="staff-rail"
        class="flex min-h-tap items-center gap-2 rounded border border-rim-strong px-3 text-sm font-semibold text-fg transition-colors duration-quick ease-out hover:bg-sunken">
        <cc-icon [name]="open() ? 'close' : 'bars'" />Menu
      </button>
      <cc-brand [home]="home()" />
      <span class="ml-auto truncate text-sm text-fg-muted">{{ config().title }}</span>
    </header>

    @if (open()) { <div (click)="open.set(false)" class="fixed inset-x-0 bottom-0 top-14 z-10 bg-fg/30 lg:hidden" aria-hidden="true"></div> }
    <div class="lg:grid lg:min-h-screen lg:grid-cols-[16rem_minmax(0,1fr)]">
      <aside id="staff-rail" [class.hidden]="!open()"
        class="fixed inset-x-0 bottom-0 top-14 z-20 overflow-y-auto border-r border-rim bg-surface p-4 shadow-lift lg:sticky lg:top-0 lg:flex lg:h-screen lg:flex-col lg:shadow-none sm:right-auto sm:w-72 lg:w-auto">
        <div class="hidden px-3 pb-6 pt-2 lg:block">
          <cc-brand [home]="home()" />
          <p class="mt-1 text-sm text-fg-muted">{{ config().title }}</p>
        </div>
        <nav [attr.aria-label]="config().title">
          <ul class="grid gap-1">
            @for (item of config().nav; track item.path) {
              <li>
                <a [routerLink]="item.path" routerLinkActive="bg-action text-on-action hover:bg-action" [routerLinkActiveOptions]="{ exact: !!item.exact }" ariaCurrentWhenActive="page"
                  class="flex min-h-tap items-center gap-3 rounded px-3 text-sm font-semibold text-fg no-underline transition-colors duration-quick ease-out hover:bg-sunken">
                  <cc-icon [name]="item.icon" />{{ item.label }}
                </a>
              </li>
            }
          </ul>
        </nav>
        <div class="mt-8 space-y-6 border-t border-rim pt-6 lg:mt-auto">
          <div>
            <p class="px-3 pb-2 text-sm text-fg-muted">Look at another area</p>
            <cc-area-switch />
          </div>
          <div>
            <p class="px-3 pb-2 text-sm text-fg-muted">Theme</p>
            <cc-theme-switch />
          </div>
        </div>
      </aside>
      <div id="content" tabindex="-1" class="min-w-0 outline-none"><router-outlet /></div>
    </div>
  `
})
export class StaffShellComponent {
  /** From the route's data (`withComponentInputBinding`). */
  readonly area = input<StaffArea>('manage');
  readonly config = computed(() => STAFF_AREAS[this.area()]);
  readonly home = computed(() => this.config().nav[0].path);
  /** Whether the rail is open below the wide layout; it is always shown on a wide screen. */
  readonly open = signal(false);

  constructor() {
    inject(Router).events.pipe(filter(event => event instanceof NavigationEnd), takeUntilDestroyed())
      .subscribe(() => this.open.set(false));
  }
}
