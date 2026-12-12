import { Component, computed, input } from '@angular/core';

export type ButtonVariant = 'primary' | 'secondary' | 'quiet' | 'danger';
export type ButtonSize = 'md' | 'lg';

const BASE = 'inline-flex min-h-tap items-center justify-center gap-2 rounded font-semibold transition-colors duration-quick ease-out ' +
  'disabled:border-rim disabled:bg-sunken disabled:text-fg-muted';
const VARIANTS: Record<ButtonVariant, string> = {
  primary: 'border border-action bg-action text-on-action hover:bg-action/85',
  secondary: 'border border-rim-strong bg-surface text-fg hover:bg-sunken',
  quiet: 'border border-transparent text-fg hover:bg-sunken disabled:bg-transparent disabled:border-transparent',
  danger: 'border border-danger bg-surface text-danger hover:bg-danger-soft'
};
const SIZES: Record<ButtonSize, string> = { md: 'px-4 text-sm', lg: 'h-14 px-6 text-base font-display font-bold' };

/**
 * The one button (D43): `<button ccButton>` keeps the native element, so `type`, `disabled` and the focus ring stay the
 * browser's. Primary is the action fill (graphite, or warm white in dark); the rest are steel.
 */
@Component({
  // eslint-disable-next-line @angular-eslint/component-selector -- an attribute on the native element it keeps (D43)
  selector: 'button[ccButton], a[ccButton]',
  template: '<ng-content />',
  host: { '[class]': 'classes()' }
})
export class ButtonComponent {
  readonly variant = input<ButtonVariant>('primary');
  readonly size = input<ButtonSize>('md');
  readonly classes = computed(() => `${BASE} ${VARIANTS[this.variant()]} ${SIZES[this.size()]}`);
}
