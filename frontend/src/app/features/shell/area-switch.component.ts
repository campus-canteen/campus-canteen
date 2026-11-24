import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter, map } from 'rxjs';
import { IconComponent } from '../../shared/icon.component';
import { AREAS } from './areas';

/**
 * The temporary area switch (until the sign-in pages): links to each role's area, the current one marked. The student's
 * area is every URL outside the staff areas, so it is worked out from the URL rather than by routerLinkActive.
 */
@Component({
  selector: 'cc-area-switch',
  imports: [RouterLink, IconComponent],
  template: `
    <nav aria-label="Areas">
      <ul class="grid gap-1">
        @for (area of areas; track area.path) {
          <li>
            <a [routerLink]="area.path" [attr.aria-current]="area.path === current() ? 'true' : null"
              class="flex min-h-tap items-center gap-3 rounded px-3 text-sm font-semibold no-underline transition-colors duration-quick ease-out hover:bg-sunken hover:text-fg"
              [class]="area.path === current() ? 'bg-sunken text-fg' : 'text-fg-muted'">
              <cc-icon [name]="area.icon" /><span class="flex-1">{{ area.label }}</span>
              @if (area.path === current()) { <cc-icon name="check" /> }
            </a>
          </li>
        }
      </ul>
    </nav>
  `
})
export class AreaSwitchComponent {
  private readonly router = inject(Router);
  readonly areas = AREAS;
  private readonly url = toSignal(
    this.router.events.pipe(filter(event => event instanceof NavigationEnd), map(() => this.router.url)),
    { initialValue: this.router.url }
  );
  /** The path of the area the URL is in. */
  readonly current = computed(() => AREAS.find(area => area.path !== '/' && (this.url().split(/[?#]/)[0] + '/').startsWith(area.path + '/'))?.path ?? '/');
}
