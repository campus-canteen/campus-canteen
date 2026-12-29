import { Component, Directive, computed, inject, input } from '@angular/core';

let nextId = 0;

/**
 * A labelled field: the label, the projected `<input ccInput>`, and a hint or an error under it. The label wraps the
 * input, and the input points at the message with `aria-describedby` and says `aria-invalid` when there is an error.
 * The error sits in a polite live region, so a screen reader hears it when it appears, wherever the focus is.
 * A secret field's reveal button (`button[ccReveal]`) goes beside the label, not in it, over the input's right edge.
 */
@Component({
  selector: 'cc-field',
  template: `
    <div class="relative">
      <!-- eslint-disable-next-line @angular-eslint/template/label-has-associated-control -- the input is projected into the label (ng-content), which the rule cannot see -->
      <label class="block">
        <span class="block text-sm font-semibold text-fg">{{ label() }}</span>
        <span class="mt-1 block"><ng-content /></span>
      </label>
      <ng-content select="[ccReveal]" />
    </div>
    <!-- Always in the page, so an error that arrives (after a submit, from the API) is read out; the hint is not news. -->
    <div aria-live="polite" data-field-error>
      @if (error()) { <p [id]="messageId" class="mt-1 text-sm font-semibold text-danger">{{ error() }}</p> }
    </div>
    @if (!error() && hint()) {
      <p [id]="messageId" class="mt-1 text-sm text-fg-muted">{{ hint() }}</p>
    }
  `,
  host: { class: 'block' }
})
export class FieldComponent {
  readonly label = input.required<string>();
  readonly hint = input('');
  readonly error = input('');
  readonly messageId = `cc-field-${++nextId}-message`;
  readonly describedBy = computed(() => (this.error() || this.hint() ? this.messageId : null));
}

/** The input inside a `cc-field` (or alone): steel well, control rim, and the field's message wired for screen readers. */
@Directive({
  selector: 'input[ccInput], select[ccInput]',
  host: {
    class: 'h-tap w-full rounded border border-rim-strong bg-surface px-3 text-control text-fg placeholder:text-fg-muted ' +
      'transition-colors duration-quick ease-out hover:border-fg aria-[invalid=true]:border-danger',
    '[attr.aria-describedby]': 'field?.describedBy() ?? null',
    '[attr.aria-invalid]': 'field?.error() ? "true" : null'
  }
})
export class InputDirective {
  readonly field = inject(FieldComponent, { optional: true });
}
