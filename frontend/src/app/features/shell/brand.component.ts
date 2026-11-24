import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

/** The mark and the name, linking to the area's home. On a phone only the mark shows; the name stays for screen readers. */
@Component({
  selector: 'cc-brand',
  imports: [RouterLink],
  template: `
    <a [routerLink]="home()" class="flex min-h-tap items-center gap-2.5 rounded text-fg no-underline">
      <!-- The mark: a gastronorm pan seen from above, two portions in it. -->
      <svg viewBox="0 0 32 32" aria-hidden="true" class="h-7 w-7 shrink-0">
        <rect x="3" y="7" width="26" height="18" rx="2" fill="none" stroke="currentColor" stroke-width="2" />
        <rect x="7" y="11" width="8" height="10" rx="1" fill="currentColor" />
        <rect x="17" y="11" width="8" height="10" rx="1" fill="currentColor" opacity=".45" />
      </svg>
      <span class="sr-only font-display text-lg font-bold leading-none sm:not-sr-only">CampusCanteen</span>
    </a>
  `
})
export class BrandComponent {
  readonly home = input('/');
}
