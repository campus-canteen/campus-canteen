import { Component, DestroyRef, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { IconComponent } from '../../shared/icon.component';
import { MOTION, REDUCED_MOTION } from '../../shared/ui/motion';
import { RailStore } from '../../core/state/rail.store';
import { AccountCardComponent } from './account-card.component';
import { BrandComponent } from './brand.component';
import { ThemeSwitchComponent } from './theme-switch.component';
import { LanguageSwitchComponent } from '../../shared/ui/language-switch.component';
import { STAFF_AREAS, StaffArea } from './areas';

/**
 * The staff areas' shell (manager, counter staff, administrator; the area comes from the route's data): a side rail on a
 * wide screen; below that, a top bar whose Menu button slides the rail in over the page, and a link in it (the current
 * page too), Escape or a tap beside the rail slides it out again.
 * The rail's foot holds the signed-in account with Sign out, the theme and Hide menu, which folds the rail to a strip of
 * the pages' icons (RailStore remembers it, item 10); the strip's Show menu brings it back. Folding, the text fades out
 * before the column narrows; unfolding, the column widens before the text fades in, so nothing wraps on the way. Every
 * class that folds is `lg:`, so the drawer below 1024 px always holds the whole rail.
 */
@Component({
  selector: 'cc-staff-shell',
  host: { '(document:keydown.escape)': 'open.set(false)' },
  imports: [RouterOutlet, RouterLink, RouterLinkActive, IconComponent, AccountCardComponent, BrandComponent, ThemeSwitchComponent, LanguageSwitchComponent],
  template: `
    <a href="#content" class="sr-only rounded bg-action px-4 py-3 text-on-action focus:not-sr-only focus:fixed focus:left-2 focus:top-2 focus:z-50" i18n="@@shell.skipToContent">Skip to content</a>
    <header class="sticky top-0 z-30 flex h-14 items-center gap-3 border-b border-rim bg-surface px-4 lg:hidden">
      <button (click)="open.set(!open())" [attr.aria-expanded]="open()" aria-controls="staff-rail"
        class="flex min-h-tap items-center gap-2 rounded border border-rim-strong px-3 text-sm font-semibold text-fg transition-colors duration-quick ease-out hover:bg-sunken">
        <cc-icon [name]="open() ? 'close' : 'bars'" /><ng-container i18n="@@shell.staff.menuButton">Menu</ng-container>
      </button>
      <cc-brand [home]="home()" />
      <span class="ml-auto truncate text-sm text-fg-muted">{{ config().title }}</span>
    </header>

    <div (click)="open.set(false)" data-backdrop [class]="open() ? 'visible opacity-100' : 'invisible opacity-0'"
      class="fixed inset-x-0 bottom-0 top-14 z-10 bg-fg/30 transition-[opacity,visibility] duration-reveal ease-out lg:hidden" aria-hidden="true"></div>
    <div [class]="narrow() ? 'lg:grid-cols-[3.5rem_minmax(0,1fr)]' : 'lg:grid-cols-[16rem_minmax(0,1fr)]'"
      class="lg:grid lg:min-h-screen lg:transition-[grid-template-columns] lg:duration-reveal lg:ease-out">
      <aside id="staff-rail" [class]="railClass()"
        class="fixed inset-x-0 bottom-0 top-14 z-20 flex-col overflow-y-auto overflow-x-hidden border-r border-rim bg-surface p-4 shadow-lift transition-[transform,visibility] duration-reveal ease-out lg:sticky lg:top-0 lg:z-20 lg:flex lg:h-screen lg:transform-none lg:shadow-none lg:transition-none sm:right-auto sm:w-72 lg:w-auto">
        <div [class]="narrow() ? 'hidden' : 'hidden lg:block ' + fade()" class="px-3 pb-6 pt-2" data-rail-head>
          <cc-brand [home]="home()" />
          <p class="mt-1 whitespace-nowrap text-sm text-fg-muted">{{ config().title }}</p>
        </div>
        <nav [attr.aria-label]="config().title">
          <ul class="grid gap-1">
            @for (item of config().nav; track item.path) {
              <li>
                <a [routerLink]="item.path" (click)="open.set(false)" routerLinkActive="bg-action text-on-action" [routerLinkActiveOptions]="{ exact: !!item.exact }" ariaCurrentWhenActive="page"
                  [class]="narrow() ? 'lg:justify-center lg:px-0' : ''"
                  class="group relative flex min-h-tap items-center gap-3 rounded px-3 text-sm font-semibold text-fg no-underline transition-colors duration-quick ease-out [&:not([aria-current=page]):hover]:bg-sunken">
                  <cc-icon [name]="item.icon" /><span [class]="label()" class="whitespace-nowrap">{{ item.label }}</span>
                  @if (narrow()) { <span aria-hidden="true" [class]="tip">{{ item.label }}</span> }
                </a>
              </li>
            }
          </ul>
        </nav>
        <div [class]="narrow() ? 'lg:hidden' : fade()" class="mt-8 space-y-6 border-t border-rim pt-6 lg:mt-auto" data-rail-foot>
          <cc-account-card class="px-3" [changePassword]="true" />
          <div>
            <p class="px-3 pb-2 text-sm text-fg-muted" i18n="@@shell.theme">Theme</p>
            <cc-theme-switch />
          </div>
          <div>
            <p class="px-3 pb-2 text-sm text-fg-muted" i18n="@@language.title">Language</p>
            <cc-language-switch />
          </div>
        </div>
        <button type="button" (click)="toggleRail()" [attr.aria-expanded]="!rail.collapsed()" aria-controls="staff-rail" data-rail-toggle
          [class]="narrow() ? 'order-first mb-4 justify-center px-0' : 'mt-4 px-3'"
          class="group relative hidden min-h-tap items-center gap-3 rounded text-sm font-semibold text-fg-muted transition-colors duration-quick ease-out hover:bg-sunken hover:text-fg lg:flex">
          <cc-icon [name]="rail.collapsed() ? 'chevron-right' : 'chevron-left'" /><span [class]="label()" class="whitespace-nowrap">{{ rail.collapsed() ? showMenu : hideMenu }}</span>
          @if (narrow()) { <span aria-hidden="true" [class]="tip">{{ showMenu }}</span> }
        </button>
      </aside>
      <div id="content" tabindex="-1" class="min-w-0 outline-none"><router-outlet /></div>
    </div>
  `
})
export class StaffShellComponent {
  protected readonly rail = inject(RailStore);
  private readonly reduced = inject(REDUCED_MOTION);
  /** From the route's data (`withComponentInputBinding`). */
  readonly area = input<StaffArea>('manage');
  readonly config = computed(() => STAFF_AREAS[this.area()]);
  readonly home = computed(() => this.config().nav[0].path);
  /** Whether the rail is open below the wide layout; it is always shown on a wide screen. */
  readonly open = signal(false);
  /** The wide rail's column is the strip (its texts gone); follows the store, after the texts faded when folding. */
  readonly narrow = signal(this.rail.collapsed());
  /** The wide rail's texts are faded out: before the column narrows, and until it has widened again. */
  readonly quiet = signal(this.rail.collapsed());

  readonly railClass = computed(() => (this.open() ? 'flex translate-x-0 visible' : 'flex -translate-x-full invisible lg:visible')
    + (this.narrow() ? ' lg:overflow-visible lg:px-1.5' : ''));
  readonly fade = computed(() => 'transition-opacity duration-quick ease-out' + (this.quiet() ? ' lg:opacity-0' : ''));
  /** A link's or the toggle's text: read aloud in the strip (its name), and fading with the rest in between. */
  readonly label = computed(() => (this.narrow() ? 'lg:sr-only ' : '') + this.fade());
  /** The strip's name for an icon, beside it on hover and keyboard focus; the link's own text is its name. */
  readonly tip = 'pointer-events-none absolute left-full top-1/2 z-30 ml-3 hidden -translate-y-1/2 whitespace-nowrap rounded border border-rim-strong '
    + 'bg-surface px-2 py-1 text-sm font-semibold text-fg opacity-0 shadow-lift transition-opacity duration-quick ease-out '
    + 'group-hover:opacity-100 group-focus-visible:opacity-100 lg:block';

  readonly showMenu = $localize`:@@shell.staff.showMenu:Show menu`;
  readonly hideMenu = $localize`:@@shell.staff.hideMenu:Hide menu`;

  private timer: ReturnType<typeof setTimeout> | undefined;

  constructor() {
    inject(Router).events.pipe(filter(event => event instanceof NavigationEnd), takeUntilDestroyed())
      .subscribe(() => this.open.set(false));
    inject(DestroyRef).onDestroy(() => clearTimeout(this.timer));
  }

  /** Folds or unfolds the wide rail in two beats (texts, then the column, or the other way); at once under reduced motion. */
  toggleRail(): void {
    this.rail.toggle();
    const collapsed = this.rail.collapsed();
    clearTimeout(this.timer);
    if (this.reduced()) {
      this.quiet.set(collapsed);
      this.narrow.set(collapsed);
    } else if (collapsed) {
      this.quiet.set(true);
      this.timer = setTimeout(() => this.narrow.set(true), MOTION.quick);
    } else {
      this.narrow.set(false);
      this.timer = setTimeout(() => this.quiet.set(false), MOTION.reveal);
    }
  }
}
