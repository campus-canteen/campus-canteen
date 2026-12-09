import { DOCUMENT } from '@angular/common';
import { Directive, ElementRef, Injector, afterNextRender, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';

/** The id every shell and the sign-in frame give the page's content: the skip link's target. */
export const CONTENT_ID = 'content';

/** Focuses `element`; a heading is not focusable by itself, so it is made a target for script only (never a tab stop). */
function focusOn(element: HTMLElement, preventScroll = false): void {
  if (/^H[1-6]$/.test(element.tagName)) element.tabIndex = -1;
  element.focus({ preventScroll });
}

/**
 * Moves the focus to the page's content, past the bars before it: what the skip link does (WCAG 2.4.1). The link
 * cannot do it by its `href` alone: with `<base href="/">` a bare `#content` is `/#content`, which left every page
 * but the menu.
 */
export function focusContent(document: Document): void {
  document.getElementById(CONTENT_ID)?.focus();
}

/** Room for the focus ring (2 px, 2 px away) and a little air, in pixels. */
const RING_ROOM = 8;

/**
 * Brings `target`, which just took the focus inside the scrolling `scroller`, clear of the scroller's edges, so its
 * focus ring is whole (WCAG 2.4.7): the browser scrolls a focused control only just into view, flush with the edge,
 * where the ring is cut, and `scroll-padding` does not move it (the menu's last day stood 1 px from the edge).
 * `coveredLeft` answers the right edge of what covers the scroller's left side for this target (a table's sticky first
 * column, which the browser's own scroll does not know about, 2.4.11), or null. On the next frame: the browser scrolls
 * after the focus event.
 */
export function revealFocused(scroller: HTMLElement, target: HTMLElement, coveredLeft?: () => number | null): void {
  if (target === scroller) return;
  requestAnimationFrame(() => {
    const box = target.getBoundingClientRect();
    const edge = scroller.getBoundingClientRect();
    const left = coveredLeft?.() ?? edge.left;
    if (box.left - RING_ROOM < left) scroller.scrollLeft -= left - (box.left - RING_ROOM);
    else if (box.right + RING_ROOM > edge.right) scroller.scrollLeft += box.right + RING_ROOM - edge.right;
    if (box.top - RING_ROOM < edge.top) scroller.scrollTop -= edge.top - (box.top - RING_ROOM);
    else if (box.bottom + RING_ROOM > edge.bottom) scroller.scrollTop += box.bottom + RING_ROOM - edge.bottom;
  });
}

/**
 * On a row or column of controls that scrolls (the menu's days, the pickup windows): the control the keyboard reaches
 * is scrolled clear of the edges (`revealFocused`). The element also needs padding as wide as the ring, for its first
 * and last control.
 */
@Directive({ selector: '[ccFocusRoom]', host: { '(focusin)': 'reveal($event)' } })
export class FocusRoomDirective {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  reveal(event: Event): void {
    revealFocused(this.host, event.target as HTMLElement);
  }
}

/** A URL's path, without its query and fragment. */
function pathOf(url: string): string {
  return url.split(/[?#]/)[0];
}

/**
 * After every navigation to another page, moves the focus to that page's `h1` (the content itself when it has none),
 * so a keyboard continues from the new page's start and a screen reader says where it is, instead of the focus staying
 * on a link of the page before or falling to the document (WCAG 2.4.3). Not on the first page (the browser's own
 * start) and not when only the query changes (another day of the menu, a notice after an action): the page is the
 * same. The router keeps the scroll position, so the focus never scrolls. Call it once, in the root component.
 */
export function followNavigation(): void {
  const document = inject(DOCUMENT);
  const injector = inject(Injector);
  let shown: string | null = null;
  inject(Router).events.pipe(filter((event): event is NavigationEnd => event instanceof NavigationEnd), takeUntilDestroyed()).subscribe(event => {
    const before = shown;
    shown = pathOf(event.urlAfterRedirects);
    if (before === null || before === shown) return;
    afterNextRender(() => {
      const target = document.querySelector<HTMLElement>(`#${CONTENT_ID} h1`) ?? document.getElementById(CONTENT_ID);
      if (target) focusOn(target, true);
    }, { injector });
  });
}

/**
 * For a component whose action replaces what had the focus (a button that turns into another, a form's next step, a
 * row that closes): returns a function that, once the change has rendered, focuses the first element in the component
 * matching `selector`. With `ifLost` it does so only when the focus fell to the document, so it never takes the focus
 * from where the person has moved it since. Call it in a field initialiser.
 */
export function focusWhenRendered(): (selector: string, options?: { ifLost?: boolean }) => void {
  const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  const document = inject(DOCUMENT);
  const injector = inject(Injector);
  return (selector, options = {}) => {
    afterNextRender(() => {
      const active = document.activeElement;
      if (options.ifLost && active && active !== document.body) return;
      const target = host.querySelector<HTMLElement>(selector);
      if (target) focusOn(target);
    }, { injector });
  };
}
