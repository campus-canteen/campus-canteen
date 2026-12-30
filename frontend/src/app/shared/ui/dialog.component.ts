import { Component, ElementRef, effect, input, output, viewChild } from '@angular/core';
import { IconComponent } from '../icon.component';

let nextId = 0;

/**
 * A modal dialog (PW3): the browser's `<dialog>` opened with `showModal()`, so the focus moves into it, stays there,
 * the page behind is inert and Escape closes it. The parent owns whether it is open (`open`) and hears every way it
 * closes (*Close*, Escape) through `closed`, then sets `open` to false. Its heading names it; it floats, so it is the
 * one place besides the ticket with `shadow-lift`, and it arrives with `animate-reveal` (off under reduced motion).
 * Its content shows only while open, but Angular creates projected content with the parent, open or not: content that
 * starts something when created (the counter's scanner and its camera) goes inside the parent's own `@if`.
 */
@Component({
  selector: 'cc-dialog',
  imports: [IconComponent],
  template: `
    <dialog #dialog [attr.aria-labelledby]="headingId" (close)="onNativeClose()"
      [class]="wide() ? 'w-[min(44rem,calc(100vw-2rem))]' : 'w-[min(28rem,calc(100vw-2rem))]'"
      class="max-h-[calc(100dvh-2rem)] overflow-y-auto rounded-lg border border-rim bg-surface p-4 text-fg shadow-lift animate-reveal backdrop:bg-scrim md:p-6">
      <div class="flex items-start justify-between gap-4">
        <h2 [id]="headingId" class="pt-1.5 font-display text-section font-bold text-fg">{{ heading() }}</h2>
        <button type="button" (click)="closed.emit()" aria-label="Close" i18n-aria-label="@@action.close" data-dialog-close
          class="inline-flex h-tap w-tap shrink-0 items-center justify-center rounded text-fg-muted transition-colors duration-quick ease-out hover:bg-sunken hover:text-fg">
          <cc-icon name="close" />
        </button>
      </div>
      @if (open()) { <ng-content /> }
    </dialog>
  `
})
export class DialogComponent {
  readonly open = input(false);
  readonly heading = input.required<string>();
  /** 44 rem instead of 28, for a form whose fields stand side by side. */
  readonly wide = input(false);
  readonly closed = output<void>();
  readonly headingId = `cc-dialog-${++nextId}`;
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    effect(() => {
      const dialog = this.dialog().nativeElement;
      if (this.open() && !dialog.open) show(dialog);
      else if (!this.open() && dialog.open) hide(dialog);
    });
  }

  /** Escape, or the dialog closed by `hide`: only the first tells the parent, which then sets `open` to false. */
  onNativeClose(): void {
    if (this.open()) this.closed.emit();
  }
}

/** `showModal` where the browser has it; jsdom (the specs) has no dialog methods, so the attribute stands in. */
function show(dialog: HTMLDialogElement): void {
  if (typeof dialog.showModal === 'function') dialog.showModal();
  else dialog.setAttribute('open', '');
}

function hide(dialog: HTMLDialogElement): void {
  if (typeof dialog.close === 'function') dialog.close();
  else dialog.removeAttribute('open');
}
