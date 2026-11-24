import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../shared/ui/button.component';

/**
 * A page whose content a later step builds (Sprint 5 plan: A3, A4, B3, and the backlog's counter and administrator
 * screens). Its heading, note and link come from the route's data, and it says where that work happens today.
 */
@Component({
  selector: 'cc-placeholder-page',
  imports: [RouterLink, ButtonComponent],
  template: `
    <main class="mx-auto max-w-3xl px-4 py-10 md:px-8 md:py-14">
      <h1 class="font-display text-4xl font-bold text-fg md:text-5xl">{{ heading() }}</h1>
      <div class="mt-6 rounded-lg border border-dashed border-rim-strong bg-surface p-6">
        <p class="max-w-prose text-base leading-7 text-fg-muted">{{ note() }}</p>
        @if (link()) { <a ccButton variant="secondary" [routerLink]="link()" class="mt-5 no-underline">{{ linkLabel() }}</a> }
      </div>
    </main>
  `
})
export class PlaceholderPageComponent {
  readonly heading = input('');
  readonly note = input('');
  readonly link = input('');
  readonly linkLabel = input('');
}
