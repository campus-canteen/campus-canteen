import { Component, DestroyRef, inject, output } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, catchError, of, switchMap } from 'rxjs';
import { AccountsApiService } from '../../core/api/accounts-api.service';
import { Profile } from '../../core/models/api.models';
import { CartStore } from '../../core/state/cart.store';
import { Language, LANGUAGES, LanguageStore } from '../../core/state/language.store';
import { SessionStore } from '../../core/state/session.store';

/**
 * Română, English or Français (D57), as three pressed-or-not buttons like the theme's, each name in its own language
 * (and marked so, `lang`), so a person who cannot read the current language still finds theirs. Before each name its
 * flag (Romania, the United Kingdom, France), drawn as an SVG file in `src/flags/` (served at `/flags/`), never an emoji,
 * which Windows shows as two letters; the flag is decoration (`alt=""`, `aria-hidden`), the name stays the button's
 * label. The buttons wrap instead of sharing three columns: in the staff rail a third of its width is narrower than a
 * flag and *Français*, which overlapped there (L3's shots); each grows to fill its line. The flags are the only colours in the UI that are not tokens: they stay the same in both themes. Choosing
 * another language stores it and reloads the app (`LanguageStore`), after sending a cart change still waiting to be
 * saved (D60), which the reload would otherwise lose. Signed in, the choice is also saved to the account (D68, R36: only
 * `language`), so every email comes in it; pressing the language already shown saves it without a reload (the emails may
 * still be in another, chosen on another device), and `saved` gives the profile back. A save that fails does not stop
 * the switch: the page's language is this device's.
 */
@Component({
  selector: 'cc-language-switch',
  template: `
    <div class="flex flex-wrap gap-0.5 rounded border border-rim bg-sunken p-0.5" role="group" aria-label="Language" i18n-aria-label="@@language.title">
      @for (option of languages; track option.code) {
        <button type="button" (click)="choose(option.code)" [attr.aria-pressed]="language.current() === option.code" [attr.lang]="option.code"
          [attr.data-language]="option.code"
          class="inline-flex min-h-[calc(var(--tap)-.375rem)] grow items-center justify-center gap-1.5 whitespace-nowrap rounded-sm border px-2 text-sm font-semibold transition-colors duration-quick ease-out"
          [class]="language.current() === option.code ? 'border-rim-strong bg-surface text-fg' : 'border-transparent text-fg-muted hover:text-fg'">
          <img [src]="'/flags/' + option.code + '.svg'" alt="" aria-hidden="true" width="18" height="12" class="h-3 w-[1.125rem] shrink-0 rounded-sm ring-1 ring-rim" data-flag>
          <span>{{ option.name }}</span>
        </button>
      }
    </div>
  `
})
export class LanguageSwitchComponent {
  private readonly destroyRef = inject(DestroyRef);
  readonly language = inject(LanguageStore);
  readonly languages = LANGUAGES;
  private readonly cart = inject(CartStore);
  private readonly session = inject(SessionStore);
  private readonly accounts = inject(AccountsApiService);
  /** The profile after the account took the language. */
  readonly saved = output<Profile>();
  private busy = false;

  choose(code: Language): void {
    if (this.busy) return;
    const signedIn = !!this.session.account();
    if (code === this.language.current() && !signedIn) return;
    this.busy = true;
    this.cart.saveNow().pipe(switchMap(() => (signedIn ? this.store(code) : of(null))), takeUntilDestroyed(this.destroyRef)).subscribe(profile => {
      this.busy = false;
      if (profile) this.saved.emit(profile);
      this.language.choose(code);
    });
  }

  private store(code: Language): Observable<Profile | null> {
    return this.accounts.updateProfile({ language: code }).pipe(catchError(() => of(null)));
  }
}
