import { registerLocaleData } from '@angular/common';
import localeRo from '@angular/common/locales/ro';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Component, LOCALE_ID, signal } from '@angular/core';
import { REDUCED_MOTION } from '../motion';
import { CHART_FACTORY } from './echarts';
import { KpiComponent } from './kpi.component';

describe('KpiComponent', () => {
  const reduced = signal(true);
  let fixture: ComponentFixture<KpiComponent>;
  const element = () => fixture.nativeElement as HTMLElement;
  const shown = () => element().querySelector('[data-kpi-value]')!.textContent!.trim();

  beforeEach(() => {
    reduced.set(true);
    TestBed.configureTestingModule({
      providers: [
        { provide: REDUCED_MOTION, useValue: reduced },
        { provide: CHART_FACTORY, useValue: () => ({ setOption: () => {}, resize: () => {}, dispose: () => {} }) }
      ]
    });
    fixture = TestBed.createComponent(KpiComponent);
    fixture.componentRef.setInput('label', 'Picked up');
    fixture.componentRef.setInput('value', 42);
  });

  it('given reduced motion, when shown, then the number shows at once, and a screen reader reads the final number only', () => {
    fixture.detectChanges();

    expect(shown()).toBe('42');
    expect(element().querySelector('[data-kpi-value]')!.getAttribute('aria-hidden')).toBe('true');
    expect(element().querySelector('.sr-only')!.textContent).toBe('42');
    expect(element().textContent).toContain('Picked up');
  });

  it('given a total, when shown, then it reads "of" the total', () => {
    fixture.componentRef.setInput('of', 120);

    fixture.detectChanges();

    expect(element().textContent).toContain('of 120');
  });

  it('given no delta and no trend, when shown, then neither a change nor a sparkline shows', () => {
    fixture.detectChanges();

    expect(element().textContent).not.toMatch(/[+−±]\d/);
    expect(element().querySelector('cc-chart')).toBeNull();
  });

  const deltas: [number, 'up-good' | 'up-bad' | 'neutral', string, string][] = [
    [3, 'up-good', '+3 since the last refresh', 'text-ok'],
    [3, 'up-bad', '+3 since the last refresh', 'text-danger'],
    [-2, 'up-good', '−2 since the last refresh', 'text-danger'],
    [-2, 'up-bad', '−2 since the last refresh', 'text-ok'],
    [0, 'up-good', '±0 since the last refresh', 'text-fg-muted'],
    [5, 'neutral', '+5 since the last refresh', 'text-fg-muted']
  ];
  for (const [delta, sense, text, colour] of deltas) {
    it(`given a change of ${delta} where ${sense}, when shown, then it reads "${text}" (sign in words) in ${colour}`, () => {
      fixture.componentRef.setInput('delta', delta);
      fixture.componentRef.setInput('deltaLabel', 'since the last refresh');
      fixture.componentRef.setInput('sense', sense);

      fixture.detectChanges();

      const line = Array.from(element().querySelectorAll('p')).find(p => p.textContent!.includes('since'))!;
      expect(line.textContent!.trim()).toBe(text);
      expect(line.classList).toContain(colour);
    });
  }

  it('given a trend, when shown, then a sparkline is drawn with the trend in words as its name', async () => {
    fixture.componentRef.setInput('trend', [3, 5, 8]);

    fixture.detectChanges();
    await fixture.whenStable();

    expect(element().querySelector('cc-chart [role="img"]')!.getAttribute('aria-label')).toBe('Picked up, trend: 3, 5, 8.');
  });

  it('given a shown number, when the value changes, then the new number shows', () => {
    fixture.detectChanges();

    fixture.componentRef.setInput('value', 43);
    fixture.detectChanges();

    expect(shown()).toBe('43');
  });

  describe('with motion', () => {
    afterEach(() => vi.useRealTimers());

    it('given motion, when shown, then the number counts up from 0 to its value over the count duration', () => {
      vi.useFakeTimers({ toFake: ['requestAnimationFrame', 'cancelAnimationFrame', 'performance'] });
      reduced.set(false);

      fixture.detectChanges();
      const first = shown();
      vi.advanceTimersByTime(200);
      fixture.detectChanges();
      const during = Number(shown());
      vi.advanceTimersByTime(1000);
      fixture.detectChanges();

      expect(first).toBe('0');
      expect(during).toBeGreaterThan(0);
      expect(during).toBeLessThan(42);
      expect(shown()).toBe('42');
      expect(element().querySelector('.sr-only')!.textContent).toBe('42');
    });

    it('given a count running, when the tile is removed, then the count stops', () => {
      vi.useFakeTimers({ toFake: ['requestAnimationFrame', 'cancelAnimationFrame', 'performance'] });
      reduced.set(false);
      fixture.detectChanges();
      vi.advanceTimersByTime(100);

      fixture.destroy();

      expect(vi.getTimerCount()).toBe(0);
    });
  });

  it('given a value with decimals and no money, when shown, then it is a number to one decimal with no unit, as before', () => {
    fixture.componentRef.setInput('value', 37.75);

    fixture.detectChanges();

    expect(shown()).toBe('37.8');
    expect(element().querySelector('.sr-only')!.textContent).toBe('37.8');
    expect(element().textContent).not.toContain('RON');
  });

  // An amount in RON (the Spending page's total and average): written as every price is, by formatRon.
  describe('money', () => {
    const read = () => element().querySelector('.sr-only')!.textContent;

    beforeEach(() => {
      fixture.componentRef.setInput('label', 'Paid in all');
      fixture.componentRef.setInput('value', 37.75);
      fixture.componentRef.setInput('money', true);
    });

    it('given an amount, when shown, then it has two decimals and RON joined by a no-break space, and a screen reader reads the same amount', () => {
      fixture.detectChanges();

      expect(shown()).toBe('37.75\u00a0RON');
      expect(element().querySelector('[data-kpi-value]')!.getAttribute('aria-hidden')).toBe('true');
      expect(read()).toBe('37.75\u00a0RON');
      expect(element().textContent).toContain('Paid in all');
    });

    const amounts: [number, string][] = [[0, '0.00'], [100, '100.00'], [12.5, '12.50'], [33.333, '33.33'], [1234.5, '1,234.50']];
    for (const [value, expected] of amounts) {
      it(`given ${value}, when shown, then it reads "${expected} RON"`, () => {
        fixture.componentRef.setInput('value', value);

        fixture.detectChanges();

        expect(shown()).toBe(`${expected}\u00a0RON`);
        expect(read()).toBe(`${expected}\u00a0RON`);
      });
    }

    it('given an amount with a total, when shown, then only the figure is an amount: "of" stays a number', () => {
      fixture.componentRef.setInput('of', 120);

      fixture.detectChanges();

      expect(shown()).toBe('37.75\u00a0RON');
      expect(element().textContent).toContain('of 120');
      expect(element().textContent).not.toContain('120.00');
    });

    it('given a shown amount, when the value changes, then the new amount shows', () => {
      fixture.detectChanges();

      fixture.componentRef.setInput('value', 50.25);
      fixture.detectChanges();

      expect(shown()).toBe('50.25\u00a0RON');
      expect(read()).toBe('50.25\u00a0RON');
    });

    it('given money set and then taken away, when shown, then the figure is a number again', () => {
      fixture.detectChanges();

      fixture.componentRef.setInput('money', false);
      fixture.detectChanges();

      expect(shown()).toBe('37.8');
    });

    describe('with motion', () => {
      afterEach(() => vi.useRealTimers());

      it('given motion, when shown, then it counts up in whole RON and ends on the exact amount, the screen reader\'s from the start', () => {
        vi.useFakeTimers({ toFake: ['requestAnimationFrame', 'cancelAnimationFrame', 'performance'] });
        reduced.set(false);

        fixture.detectChanges();
        const first = shown();
        const readAtFirst = read();
        vi.advanceTimersByTime(200);
        fixture.detectChanges();
        const during = shown();
        vi.advanceTimersByTime(1000);
        fixture.detectChanges();

        expect(first).toBe('0.00\u00a0RON');
        expect(readAtFirst).toBe('37.75\u00a0RON');
        expect(during).toMatch(/^\d+\.00\u00a0RON$/);
        expect(parseFloat(during)).toBeGreaterThan(0);
        expect(parseFloat(during)).toBeLessThan(37.75);
        expect(shown()).toBe('37.75\u00a0RON');
        expect(read()).toBe('37.75\u00a0RON');
      });
    });
  });

  describe('pulse', () => {
    const tile = () => element().querySelector('div')!;
    afterEach(() => vi.useRealTimers());

    function changeOnce(pulse: boolean): void {
      vi.useFakeTimers({ toFake: ['requestAnimationFrame', 'cancelAnimationFrame', 'performance'] });
      reduced.set(false);
      if (pulse) fixture.componentRef.setInput('pulse', true);
      fixture.detectChanges();
      vi.advanceTimersByTime(1000);
      fixture.componentRef.setInput('value', 45);
      fixture.detectChanges();
    }

    it('given a live tile with motion, when it first shows, then it does not pulse', () => {
      vi.useFakeTimers({ toFake: ['requestAnimationFrame', 'cancelAnimationFrame', 'performance'] });
      reduced.set(false);
      fixture.componentRef.setInput('pulse', true);

      fixture.detectChanges();

      expect(tile().hasAttribute('data-pulse')).toBe(false);
    });

    it('given a live tile with motion, when its number changes, then it pulses once, and stops when the pulse ends', () => {
      changeOnce(true);
      const during = tile().hasAttribute('data-pulse');

      tile().dispatchEvent(new Event('animationend'));
      fixture.detectChanges();

      expect(during).toBe(true);
      expect(tile().classList).not.toContain('animate-pulse-once');
      expect(tile().hasAttribute('data-pulse')).toBe(false);
    });

    it('given a tile that is not live, when its number changes, then it does not pulse', () => {
      changeOnce(false);

      expect(tile().hasAttribute('data-pulse')).toBe(false);
    });

    it('given a live tile under reduced motion, when its number changes, then it does not pulse', () => {
      fixture.componentRef.setInput('pulse', true);
      fixture.detectChanges();

      fixture.componentRef.setInput('value', 45);
      fixture.detectChanges();

      expect(tile().hasAttribute('data-pulse')).toBe(false);
    });
  });
});

describe('KpiComponent in Romanian', () => {
  let fixture: ComponentFixture<KpiComponent>;
  const element = () => fixture.nativeElement as HTMLElement;

  beforeEach(() => {
    registerLocaleData(localeRo);
    TestBed.configureTestingModule({
      providers: [
        { provide: LOCALE_ID, useValue: 'ro' },
        { provide: REDUCED_MOTION, useValue: signal(true) },
        { provide: CHART_FACTORY, useValue: () => ({ setOption: () => {}, resize: () => {}, dispose: () => {} }) }
      ]
    });
    fixture = TestBed.createComponent(KpiComponent);
  });

  it('given a value with a decimal, when shown, then it is written in the locale, to one decimal', () => {
    fixture.componentRef.setInput('label', 'Abatere, porții pe zi');
    fixture.componentRef.setInput('value', 6.34);

    fixture.detectChanges();

    expect(element().querySelector('[data-kpi-value]')!.textContent!.trim()).toBe('6,3');
    expect(element().querySelector('.sr-only')!.textContent).toBe('6,3');
  });

  it('given an amount, when shown, then it is written as the locale writes a price: a decimal comma, a point for thousands, then RON', () => {
    fixture.componentRef.setInput('label', 'Plătit în total');
    fixture.componentRef.setInput('value', 1237.75);
    fixture.componentRef.setInput('money', true);

    fixture.detectChanges();

    expect(element().querySelector('[data-kpi-value]')!.textContent!.trim()).toBe('1.237,75\u00a0RON');
    expect(element().querySelector('.sr-only')!.textContent).toBe('1.237,75\u00a0RON');
  });
});

// The page's way of asking for an amount: the bare attribute, as on `<cc-kpi … money />`.
@Component({ selector: 'cc-kpi-host', imports: [KpiComponent], template: '<cc-kpi label="Average per order" [value]="12.5" money />' })
class KpiHostComponent {}

describe('KpiComponent with the money attribute', () => {
  it('given the bare attribute in a template, when shown, then the figure is an amount in RON', () => {
    TestBed.configureTestingModule({ providers: [{ provide: REDUCED_MOTION, useValue: signal(true) }] });
    const fixture = TestBed.createComponent(KpiHostComponent);

    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('[data-kpi-value]')!.textContent!.trim()).toBe('12.50\u00a0RON');
  });
});
