import { TestBed } from '@angular/core/testing';
import {
  LANGUAGE_KEY, LanguageStore, RELOAD, activeLanguage, fetchTranslations, localeOf, pickLanguage, storedLanguage, useLanguage
} from './language.store';

describe('pickLanguage', () => {
  const cases: { stored: string | null; browser: string[]; expected: string; when: string }[] = [
    { stored: 'fr', browser: ['ro-RO'], expected: 'fr', when: 'a stored choice and another browser language' },
    { stored: null, browser: ['ro-RO', 'en-US'], expected: 'ro', when: 'nothing stored and a Romanian browser' },
    { stored: null, browser: ['de-DE', 'FR-ca'], expected: 'fr', when: 'nothing stored, the first of ours second in the list' },
    { stored: 'de', browser: ['en-GB'], expected: 'en', when: 'a stored value that is not ours' },
    { stored: null, browser: ['de-DE', 'es'], expected: 'en', when: 'none of the browser\'s languages ours' },
    { stored: null, browser: [], expected: 'en', when: 'no browser languages at all' }
  ];

  for (const { stored, browser, expected, when } of cases) {
    it(`given ${when}, when picking, then the app starts in ${expected}`, () => {
      const language = pickLanguage(stored, browser);

      expect(language).toBe(expected);
    });
  }
});

describe('localeOf', () => {
  it('given English, when asked for its locale, then it is British English (day before month)', () => {
    expect(localeOf('en')).toBe('en-GB');
  });

  it('given Romanian or French, when asked for their locales, then they are the language itself', () => {
    expect([localeOf('ro'), localeOf('fr')]).toEqual(['ro', 'fr']);
  });
});

describe('storedLanguage', () => {
  beforeEach(() => localStorage.clear());

  it('given a stored choice, when read, then it is returned as stored', () => {
    localStorage.setItem(LANGUAGE_KEY, 'ro');

    expect(storedLanguage()).toBe('ro');
  });

  it('given nothing stored, when read, then it is null', () => {
    expect(storedLanguage()).toBeNull();
  });
});

describe('fetchTranslations', () => {
  const file = { locale: 'ro', translations: { 'nav.menu': 'Meniu' } };

  it('given English, when fetching, then nothing is fetched: English is the source', async () => {
    const get = vi.fn();

    const translations = await fetchTranslations('en', get);

    expect(translations).toBeNull();
    expect(get).not.toHaveBeenCalled();
  });

  it('given Romanian, when its file is served, then its translations are returned from /locale/messages.ro.json', async () => {
    const get = vi.fn().mockResolvedValue(new Response(JSON.stringify(file), { status: 200 }));

    const translations = await fetchTranslations('ro', get);

    expect(get).toHaveBeenCalledWith('/locale/messages.ro.json');
    expect(translations).toEqual({ 'nav.menu': 'Meniu' });
  });

  it('given French, when its file is missing, then nothing is returned and the app starts in English', async () => {
    const get = vi.fn().mockResolvedValue(new Response('', { status: 404 }));

    const translations = await fetchTranslations('fr', get);

    expect(translations).toBeNull();
  });

  it('given Romanian, when the request fails, then nothing is returned and the app starts in English', async () => {
    const get = vi.fn().mockRejectedValue(new TypeError('offline'));

    const translations = await fetchTranslations('ro', get);

    expect(translations).toBeNull();
  });

  it('given a file that is not JSON, when fetched, then nothing is returned', async () => {
    const get = vi.fn().mockResolvedValue(new Response('<html>', { status: 200 }));

    const translations = await fetchTranslations('ro', get);

    expect(translations).toBeNull();
  });
});

describe('LanguageStore', () => {
  let reloads: number;

  beforeEach(() => {
    localStorage.clear();
    reloads = 0;
    TestBed.configureTestingModule({ providers: [{ provide: RELOAD, useValue: () => reloads++ }] });
  });

  afterEach(() => useLanguage('en'));

  it('given the app started in French, when created, then the current language is French', () => {
    useLanguage('fr');

    const store = TestBed.inject(LanguageStore);

    expect(store.current()).toBe('fr');
    expect(activeLanguage()).toBe('fr');
  });

  it('given English, when choosing Romanian, then the choice is stored and the page reloads', () => {
    const store = TestBed.inject(LanguageStore);

    store.choose('ro');

    expect(localStorage.getItem(LANGUAGE_KEY)).toBe('ro');
    expect(reloads).toBe(1);
  });

  it('given English, when choosing English again, then nothing is stored and nothing reloads', () => {
    const store = TestBed.inject(LanguageStore);

    store.choose('en');

    expect(localStorage.getItem(LANGUAGE_KEY)).toBeNull();
    expect(reloads).toBe(0);
  });
});
