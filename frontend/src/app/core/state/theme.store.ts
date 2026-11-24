import { DOCUMENT } from '@angular/common';
import { Injectable, effect, inject, signal } from '@angular/core';

/** `system` follows the device (prefers-color-scheme); `light` and `dark` are the user's stored choice (D43). */
export type ThemeChoice = 'system' | 'light' | 'dark';

export const THEME_KEY = 'cc.theme';

/**
 * The theme the user chose. The colours live in styles.css; this store only sets `data-theme` on <html> (nothing for
 * `system`, so the media query decides) and remembers the choice in localStorage.
 */
@Injectable({ providedIn: 'root' })
export class ThemeStore {
  private readonly root = inject(DOCUMENT).documentElement;
  readonly choice = signal<ThemeChoice>(readChoice());

  constructor() {
    effect(() => {
      const choice = this.choice();
      if (choice === 'system') this.root.removeAttribute('data-theme');
      else this.root.setAttribute('data-theme', choice);
      try {
        if (choice === 'system') localStorage.removeItem(THEME_KEY);
        else localStorage.setItem(THEME_KEY, choice);
      } catch { /* storage unavailable: the choice lasts for this visit */ }
    });
  }
}

function readChoice(): ThemeChoice {
  try {
    const stored = localStorage.getItem(THEME_KEY);
    return stored === 'light' || stored === 'dark' ? stored : 'system';
  } catch {
    return 'system';
  }
}
