import { Component, inject } from '@angular/core';
import { ThemeChoice, ThemeStore } from '../../core/state/theme.store';

/**
 * Device, light or dark (ThemeStore), as three pressed-or-not buttons on a row that wraps, each growing to fill its line:
 * three equal columns cut the Romanian *Dispozitiv* and *Întunecat* in the staff rail (L3's shots).
 */
@Component({
  selector: 'cc-theme-switch',
  template: `
    <div class="flex flex-wrap gap-0.5 rounded border border-rim bg-sunken p-0.5" role="group" aria-label="Theme" i18n-aria-label="@@shell.theme">
      @for (option of themes; track option.value) {
        <button (click)="theme.choice.set(option.value)" [attr.aria-pressed]="theme.choice() === option.value"
          class="min-h-[calc(var(--tap)-.375rem)] grow whitespace-nowrap rounded-sm border px-2 text-sm font-semibold transition-colors duration-quick ease-out"
          [class]="theme.choice() === option.value ? 'border-rim-strong bg-surface text-fg' : 'border-transparent text-fg-muted hover:text-fg'">{{ option.label }}</button>
      }
    </div>
  `
})
export class ThemeSwitchComponent {
  readonly theme = inject(ThemeStore);
  readonly themes: { value: ThemeChoice; label: string }[] = [
    { value: 'system', label: $localize`:@@theme.device:Device` },
    { value: 'light', label: $localize`:@@theme.light:Light` },
    { value: 'dark', label: $localize`:@@theme.dark:Dark` }
  ];
}
