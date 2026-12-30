import { Component, input } from '@angular/core';

/**
 * The one empty state (Sprint 9 item 10): a dashed frame, like a place on the line with no pan in it, with what is
 * missing as its `heading`, then (projected) one line on what fills it, and a `ccButton` when there is a page to go to.
 * For a list or a page that has nothing to show; never for an error, or for something still loading.
 */
@Component({
  selector: 'cc-empty',
  template: `
    <div class="rounded-lg border border-dashed border-rim-strong p-6 text-center md:p-8">
      <p class="font-display text-section font-bold text-fg">{{ heading() }}</p>
      <div class="mx-auto mt-1 max-w-prose text-sm text-fg-muted empty:hidden"><ng-content /></div>
      <div class="mt-4 empty:hidden"><ng-content select="[ccButton]" /></div>
    </div>
  `,
  host: { class: 'block' }
})
export class EmptyComponent {
  readonly heading = input.required<string>();
}
