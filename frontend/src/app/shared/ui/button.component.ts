import { Component, computed, input } from '@angular/core';

export type ButtonVariant = 'primary' | 'secondary' | 'quiet' | 'danger';
export type ButtonSize = 'sm' | 'md' | 'lg';

const BASE = 'inline-flex items-center justify-center gap-2 rounded font-semibold transition-colors duration-quick ease-out ' +
  'disabled:border-rim disabled:bg-sunken disabled:text-fg-muted';
const VARIANTS: Record<ButtonVariant, string> = {
  primary: 'border border-action bg-action text-on-action hover:bg-action/85',
  secondary: 'border border-rim-strong/60 bg-surface text-fg hover:bg-sunken',
  quiet: 'border border-transparent text-fg hover:bg-sunken disabled:bg-transparent disabled:border-transparent',
  danger: 'border border-danger/50 bg-surface text-danger hover:bg-danger-soft'
};
const SIZES: Record<ButtonSize, string> = {
  /** A row's actions in a table: 28 px with a mouse, a finger's 44 px on touch. */
  sm: 'min-h-tap-sm px-2.5 text-sm',
  md: 'min-h-tap px-3.5 text-sm',
  lg: 'h-tap-lg px-5 text-base font-display font-bold'
};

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
