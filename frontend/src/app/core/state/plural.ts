import { activeLanguage, localeOf } from './language.store';

/** A count's text in each plural form our languages use: English and French need `one` and `other`, Romanian also `few`. */
export interface PluralTexts {
  one: string;
  few: string;
  other: string;
}

/**
 * The text for a count in the app's language (D57), for a count in TypeScript; a template uses ICU (`{n, plural, …}`)
 * instead. Romanian: 1 is `one`, 0 and 2–19 (and 101–119…) are `few`, 20 and up `other` ("20 de feluri"); English and
 * French have no `few`. Each text is a `$localize` message of its own, so every language translates all three.
 */
export function plural(count: number, texts: PluralTexts): string {
  const form = new Intl.PluralRules(localeOf(activeLanguage())).select(count);
  return form === 'one' ? texts.one : form === 'few' ? texts.few : texts.other;
}
