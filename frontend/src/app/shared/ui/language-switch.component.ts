import { Component, inject } from '@angular/core';
import { LANGUAGES, LanguageStore } from '../../core/state/language.store';

/**
 * Română, English or Français (D57), as three pressed-or-not buttons like the theme's, each name in its own language
 * (and marked so, `lang`), so a person who cannot read the current language still finds theirs. Choosing another
 * language stores it and reloads the app (`LanguageStore`).
 */
@Component({
  selector: 'cc-language-switch',
  template: `
    <div class="grid grid-cols-3 gap-1" role="group" aria-label="Language" i18n-aria-label="@@language.title">
      @for (option of languages; track option.code) {
        <button type="button" (click)="language.choose(option.code)" [attr.aria-pressed]="language.current() === option.code" [attr.lang]="option.code"
          [attr.data-language]="option.code"
          class="min-h-tap rounded border px-2 text-sm font-semibold transition-colors duration-quick ease-out"
          [class]="language.current() === option.code ? 'border-action bg-action text-on-action' : 'border-rim-strong text-fg hover:bg-sunken'">{{ option.name }}</button>
      }
    </div>
  `
})
export class LanguageSwitchComponent {
  readonly language = inject(LanguageStore);
  readonly languages = LANGUAGES;
}
