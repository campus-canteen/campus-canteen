import { registerLocaleData } from '@angular/common';
import localeEnGb from '@angular/common/locales/en-GB';
import localeFr from '@angular/common/locales/fr';
import localeRo from '@angular/common/locales/ro';
import { LOCALE_ID } from '@angular/core';
import { loadTranslations } from '@angular/localize';
import { Language, fetchTranslations, localeOf, pickLanguage, storedLanguage, useLanguage } from './app/core/state/language.store';

/**
 * Starts the app in the chosen language (D57): the translations are loaded before anything imports a component, since
 * `$localize` texts outside templates (error messages, navigation, page titles) are read when their module loads. So
 * the app itself is imported only after `loadTranslations`.
 */
async function start(): Promise<void> {
  const wanted = pickLanguage(storedLanguage(), navigator.languages ?? []);
  const translations = await fetchTranslations(wanted, fetch);
  if (translations) loadTranslations(translations);
  const language: Language = translations ? wanted : 'en';

  useLanguage(language);
  registerLocaleData(localeEnGb);
  registerLocaleData(localeRo);
  registerLocaleData(localeFr);
  document.documentElement.lang = language;

  const [{ bootstrapApplication }, { AppComponent }, { appConfig }] = await Promise.all([
    import('@angular/platform-browser'),
    import('./app/app.component'),
    import('./app/app.config')
  ]);
  await bootstrapApplication(AppComponent, { providers: [...appConfig.providers, { provide: LOCALE_ID, useValue: localeOf(language) }] });
}

start().catch((error: unknown) => console.error(error));
