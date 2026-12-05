import { registerLocaleData } from '@angular/common';
import localeRo from '@angular/common/locales/ro';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { LOCALE_ID, signal } from '@angular/core';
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
  it('given a value with a decimal, when shown, then it is written in the locale, to one decimal', () => {
    registerLocaleData(localeRo);
    TestBed.configureTestingModule({
      providers: [
        { provide: LOCALE_ID, useValue: 'ro' },
        { provide: REDUCED_MOTION, useValue: signal(true) },
        { provide: CHART_FACTORY, useValue: () => ({ setOption: () => {}, resize: () => {}, dispose: () => {} }) }
      ]
    });
    const fixture = TestBed.createComponent(KpiComponent);
    fixture.componentRef.setInput('label', 'Abatere, porții pe zi');
    fixture.componentRef.setInput('value', 6.34);

    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('[data-kpi-value]')!.textContent!.trim()).toBe('6,3');
    expect(element.querySelector('.sr-only')!.textContent).toBe('6,3');
  });
});
