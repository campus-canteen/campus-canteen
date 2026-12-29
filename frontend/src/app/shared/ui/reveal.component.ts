import { Component, DestroyRef, Directive, ElementRef, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NgForm } from '@angular/forms';
import { IconComponent } from '../icon.component';

let nextId = 0;

/**
 * A secret typed into a field (a password, the authenticator code): hidden as `type="password"` until its reveal button
 * shows it, and hidden again when its form is submitted. `name` and `autocomplete` stay as written, so password managers
 * still fill it. The right padding keeps the text clear of the button.
 */
@Directive({
  selector: 'input[ccSecret]',
  exportAs: 'ccSecret',
  host: {
    class: 'pr-12',
    '[id]': 'id',
    '[type]': 'shown() ? "text" : "password"'
  }
})
export class SecretInputDirective {
  private readonly element = inject<ElementRef<HTMLInputElement>>(ElementRef).nativeElement;
  readonly id = `cc-secret-${++nextId}`;
  readonly shown = signal(false);

  constructor() {
    inject(NgForm, { optional: true })?.ngSubmit.pipe(takeUntilDestroyed(inject(DestroyRef))).subscribe(() => this.hide());
  }

  /** Shows or hides the text, keeping the caret where it was when the input has focus. */
  toggle(): void {
    const input = this.element;
    const focused = input.ownerDocument.activeElement === input;
    const [start, end] = [input.selectionStart, input.selectionEnd];
    this.shown.update(shown => !shown);
    input.type = this.shown() ? 'text' : 'password';
    if (focused && start !== null && end !== null) input.setSelectionRange(start, end);
  }

  hide(): void {
    this.shown.set(false);
    this.element.type = 'password';
  }
}

/**
 * The show / hide button of a secret field, placed in `cc-field`'s action slot (outside its label, so the input's name
 * stays the label alone): `<button ccReveal [secret]="pw" noun="password">`. A pointer press keeps the focus and the
 * caret in the input; from the keyboard the focus stays on the button, which says whether the text shows (`aria-pressed`).
 */
@Component({
  // eslint-disable-next-line @angular-eslint/component-selector -- an attribute on the native element it keeps (D43)
  selector: 'button[ccReveal]',
  imports: [IconComponent],
  template: `<cc-icon [name]="secret().shown() ? 'eye-off' : 'eye'" />`,
  host: {
    type: 'button',
    class: 'absolute bottom-0 right-0 inline-flex h-tap w-tap items-center justify-center rounded text-fg-muted ' +
      'transition-colors duration-quick ease-out hover:text-fg',
    '[attr.aria-label]': 'label()',
    '[attr.aria-pressed]': 'secret().shown()',
    '[attr.aria-controls]': 'secret().id',
    '(mousedown)': '$event.preventDefault()',
    '(click)': 'secret().toggle()'
  }
})
export class RevealButtonComponent {
  readonly secret = input.required<SecretInputDirective>();
  /** What the field holds, in lower case: "password" or "code". */
  readonly noun = input<'password' | 'code'>('password');
  /** Whole phrases, not "Show" + noun: each language orders and inflects them its own way (D57). */
  readonly label = computed(() => {
    const shown = this.secret().shown();
    if (this.noun() === 'code') return shown ? $localize`:@@reveal.hideCode:Hide code` : $localize`:@@reveal.showCode:Show code`;
    return shown ? $localize`:@@reveal.hidePassword:Hide password` : $localize`:@@reveal.showPassword:Show password`;
  });
}
