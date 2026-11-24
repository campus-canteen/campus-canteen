import { Component, inject } from '@angular/core';
import { ThemeChoice, ThemeStore } from '../../core/state/theme.store';

/** Device, light or dark (ThemeStore), as three pressed-or-not buttons. */
@Component({
  selector: 'cc-theme-switch',
  template: `
    <div class="grid grid-cols-3 gap-1" role="group" aria-label="Theme">
      @for (option of themes; track option.value) {
        <button (click)="theme.choice.set(option.value)" [attr.aria-pressed]="theme.choice() === option.value"
          class="min-h-tap rounded border px-2 text-sm font-semibold transition-colors duration-quick ease-out"
          [class]="theme.choice() === option.value ? 'border-action bg-action text-on-action' : 'border-rim-strong text-fg hover:bg-sunken'">{{ option.label }}</button>
      }
    </div>
  `
})
export class ThemeSwitchComponent {
  readonly theme = inject(ThemeStore);
  readonly themes: { value: ThemeChoice; label: string }[] = [
    { value: 'system', label: 'Device' }, { value: 'light', label: 'Light' }, { value: 'dark', label: 'Dark' }
  ];
}
