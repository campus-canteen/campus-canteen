import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import localeRo from '@angular/common/locales/ro';
import localeEnGb from '@angular/common/locales/en-GB';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { RonPipe, formatRon } from './ron.pipe';

describe('formatRon', () => {
  beforeAll(() => {
    registerLocaleData(localeEnGb);
    registerLocaleData(localeRo);
    registerLocaleData(localeFr);
  });

  const cases: [string, number, string][] = [
    ['en-GB', 12.5, '12.50 RON'],
    ['ro', 12.5, '12,50 RON'],
    ['fr', 12.5, '12,50 RON'],
    ['ro', 7, '7,00 RON']
  ];
  for (const [locale, amount, expected] of cases) {
    it(`given ${amount} in ${locale}, when formatted, then it reads "${expected}", the unit after the number`, () => {
      expect(formatRon(amount, locale)).toBe(expected);
    });
  }

  it('given the app in Romanian, when the pipe formats a price, then it follows LOCALE_ID', () => {
    TestBed.configureTestingModule({ providers: [{ provide: LOCALE_ID, useValue: 'ro' }] });

    const text = TestBed.runInInjectionContext(() => new RonPipe()).transform(12.5);

    expect(text).toBe('12,50 RON');
  });
});
