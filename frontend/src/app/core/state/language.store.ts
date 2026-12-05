import { Injectable, InjectionToken, inject, signal } from '@angular/core';

/** The UI's three languages (D57). English is the source: the templates keep its text, the others are translations. */
export type Language = 'ro' | 'en' | 'fr';

/** Each language named in its own words, as the switch shows it. */
export const LANGUAGES: readonly { code: Language; name: string }[] = [
  { code: 'ro', name: 'Română' },
  { code: 'en', name: 'English' },
  { code: 'fr', name: 'Français' }
];

export const LANGUAGE_KEY = 'cc.language';

/** Angular's locale for a language: its dates, numbers and RON amounts. English is British English (day before month). */
export function localeOf(language: Language): string {
  return language === 'en' ? 'en-GB' : language;
}

function isLanguage(value: string | null | undefined): value is Language {
  return value === 'ro' || value === 'en' || value === 'fr';
}

/**
 * The language to start in (D57): the stored choice, else the first of the browser's languages that is one of ours
 * (`ro-RO` counts as `ro`), else English.
 */
export function pickLanguage(stored: string | null, browser: readonly string[]): Language {
  if (isLanguage(stored)) return stored;
  for (const tag of browser) {
    const primary = tag.split('-')[0].toLowerCase();
    if (isLanguage(primary)) return primary;
  }
  return 'en';
}

/** The stored choice, or null (none, or no storage). */
export function storedLanguage(): string | null {
  try {
    return localStorage.getItem(LANGUAGE_KEY);
  } catch {
    return null;
  }
}

/**
 * The translations of a language, fetched from `/locale/messages.<language>.json` (Angular's JSON format, copied there
 * by the build from `src/locale/`), or null when it is English (the source) or the file cannot be read: the app then
 * starts in English rather than not at all.
 */
export async function fetchTranslations(language: Language, get: typeof fetch): Promise<Record<string, string> | null> {
  if (language === 'en') return null;
  try {
    const response = await get(`/locale/messages.${language}.json`);
    if (!response.ok) return null;
    const file = (await response.json()) as { translations?: Record<string, string> };
    return file.translations ?? null;
  } catch {
    return null;
  }
}

let active: Language = 'en';

/** Called once by `main.ts` before the app starts, with the language whose translations were loaded. */
export function useLanguage(language: Language): void {
  active = language;
}

/** The language the app runs in. Fixed for the visit: changing it reloads the app. */
export function activeLanguage(): Language {
  return active;
}

/** Reloads the page; a token so specs can see it without leaving the page. */
export const RELOAD = new InjectionToken<() => void>('RELOAD', { providedIn: 'root', factory: () => () => location.reload() });

/**
 * The language the app runs in, and the switch (D57): choosing another one stores it and reloads, since the
 * translations are loaded before the app starts. The cart survives the reload: a new order's in the API (the switch
 * sends a change still waiting first), a change of a placed order in `sessionStorage` (`CartStore`, D60).
 */
@Injectable({ providedIn: 'root' })
export class LanguageStore {
  private readonly reload = inject(RELOAD);
  readonly current = signal<Language>(activeLanguage()).asReadonly();

  choose(language: Language): void {
    if (language === this.current()) return;
    try {
      localStorage.setItem(LANGUAGE_KEY, language);
    } catch { /* storage unavailable: the reload falls back to the browser's language */ }
    this.reload();
  }
}
