import { registerLocaleData } from '@angular/common';
import localeRo from '@angular/common/locales/ro';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { useLanguage } from '../../core/state/language.store';
import { LikedComponent, likedText } from './liked.component';

// A dish's liked share in words (R31, D65), shared by the period report, Dishes and Forecast (Sprint 8 item 4).
describe('likedText', () => {
  afterEach(() => useLanguage('en'));

  it('given one rating, when worded, then it says the share of 1 rating, the number and its unit kept together', () => {
    const text = likedText(1, 1, 'en-GB');

    expect(text).toBe('100 % of 1 rating');
  });

  it('given a share with decimals, when worded, then it is a whole percent of the ratings', () => {
    const text = likedText(0.6667, 3, 'en-GB');

    expect(text).toBe('67 % of 3 ratings');
  });

  it('given Romanian and thousands of ratings, when worded, then the numbers follow the locale', () => {
    registerLocaleData(localeRo);
    useLanguage('ro');

    const text = likedText(0.84, 1234, 'ro');

    expect(text).toBe('84 % of 1.234 ratings');
  });
});

describe('LikedComponent', () => {
  let fixture: ComponentFixture<LikedComponent>;
  const element = () => fixture.nativeElement as HTMLElement;

  beforeEach(() => {
    fixture = TestBed.createComponent(LikedComponent);
  });

  it('given a rated dish, when shown, then it reads the share and its count', () => {
    fixture.componentRef.setInput('share', 0.84);
    fixture.componentRef.setInput('ratings', 25);

    fixture.detectChanges();

    expect(element().textContent!.trim()).toBe('84 % of 25 ratings');
  });

  it('given no rating, when shown, then it is a dash hidden from screen readers, which hear Not rated', () => {
    fixture.componentRef.setInput('share', null);
    fixture.componentRef.setInput('ratings', 0);

    fixture.detectChanges();

    expect(element().querySelector('[aria-hidden="true"]')!.textContent).toBe('–');
    expect(element().querySelector('.sr-only')!.textContent).toBe('Not rated');
  });

  it('given a share of 0 from real ratings, when shown, then it says 0 %, not the dash', () => {
    fixture.componentRef.setInput('share', 0);
    fixture.componentRef.setInput('ratings', 2);

    fixture.detectChanges();

    expect(element().textContent!.trim()).toBe('0 % of 2 ratings');
  });
});
