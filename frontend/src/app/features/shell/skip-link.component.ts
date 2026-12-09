import { DOCUMENT } from '@angular/common';
import { Component, inject } from '@angular/core';
import { focusContent } from '../../shared/ui/focus';

/**
 * *Skip to content*, the first thing a keyboard reaches in a shell, shown only while it has the focus (WCAG 2.4.1).
 * It moves the focus itself and stays on the page: its `href` alone would open `/#content` (`<base href="/">`),
 * which is the menu, whatever page it was pressed on.
 */
@Component({
  selector: 'cc-skip-link',
  template: `<a href="#content" (click)="skip($event)" class="sr-only rounded bg-action px-4 py-3 text-on-action focus:not-sr-only focus:fixed focus:left-2 focus:top-2 focus:z-50" i18n="@@shell.skipToContent">Skip to content</a>`
})
export class SkipLinkComponent {
  private readonly document = inject(DOCUMENT);

  skip(event: Event): void {
    event.preventDefault();
    focusContent(this.document);
  }
}
