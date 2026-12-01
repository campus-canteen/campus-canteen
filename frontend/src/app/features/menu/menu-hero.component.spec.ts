import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { REDUCED_MOTION } from '../../shared/ui/motion';
import { MenuHeroComponent } from './menu-hero.component';
import { words } from '../../../testing/dom';

describe('MenuHeroComponent', () => {
  const reduced = signal(true);
  let fixture: ComponentFixture<MenuHeroComponent>;
  const element = () => fixture.nativeElement as HTMLElement;
  const ring = () => element().querySelector('[data-cutoff-ring]');
  const arc = () => ring()!.querySelectorAll('circle')[1];
  const state = () => element().querySelector('[data-hero-state]')!;
  const stateWords = () => state().querySelector('p[aria-hidden="true"]')!;
  const portions = () => element().querySelector('[data-hero-portions]');
  const segments = () => Array.from(portions()!.querySelectorAll('[aria-hidden="true"] > span')) as HTMLElement[];
  const set = (inputs: Record<string, unknown>) => {
    for (const [name, value] of Object.entries(inputs)) fixture.componentRef.setInput(name, value);
  };
  const open = {
    cutoff: '10:00', deadline: 'Orders close in 1 h, at 10:00.', today: true, closed: false, secondsToCutoff: 3600, countdown: '1 h',
    portions: [{ category: 'Soup', left: 30, total: 40 }, { category: 'Main', left: 0, total: 20 }], soldOut: 2
  };

  beforeEach(() => {
    reduced.set(true);
    TestBed.configureTestingModule({ providers: [{ provide: REDUCED_MOTION, useValue: reduced }] });
    fixture = TestBed.createComponent(MenuHeroComponent);
    fixture.componentRef.setInput('heading', 'Today’s menu, Mon 2 Nov');
  });

  it('given no menu chosen, when shown, then only the heading shows', () => {
    fixture.detectChanges();

    expect(element().querySelector('h1')!.textContent).toBe('Today’s menu, Mon 2 Nov');
    expect(element().querySelector('[data-hero-state]')).toBeNull();
    expect(portions()).toBeNull();
  });

  it('given the cutoff, when shown, then the intro says until when an order can change', () => {
    set({ cutoff: '10:00' });

    fixture.detectChanges();

    expect(element().textContent).toContain('until 10:00 on its day');
  });

  it('given today open, when shown, then a ring drains to the share of the day left, with the countdown beside it and the deadline for screen readers', () => {
    set(open);

    fixture.detectChanges();

    expect(arc().getAttribute('stroke-dashoffset')).toBe('90');
    expect(ring()!.textContent).toBe('10:00');
    expect(words(stateWords())).toBe('Orders close in 1 h at 10:00 today');
    expect(state().querySelector('.sr-only')!.textContent).toBe('Orders close in 1 h, at 10:00.');
  });

  it('given today with no countdown yet, when shown, then it says the cutoff today', () => {
    set({ ...open, countdown: '', secondsToCutoff: null });

    fixture.detectChanges();

    expect(words(stateWords())).toBe('Orders close at 10:00 today');
    expect(arc().getAttribute('stroke-dashoffset')).toBe('100');
  });

  it('given today closed, when shown, then the ring is empty and it says ordering closed and what the student can still do', () => {
    set({ ...open, closed: true, secondsToCutoff: null, countdown: '', deadline: 'Ordering closed at 10:00.' });

    fixture.detectChanges();

    expect(arc().getAttribute('stroke-dashoffset')).toBe('100');
    expect(words(stateWords())).toBe('Ordering closed at 10:00 You can still look, or pick a later day.');
    expect(state().querySelector('.sr-only')!.textContent).toBe('Ordering closed at 10:00. You can still look, or pick a later day.');
  });

  it('given a later day, when shown, then there is no ring and it names the cutoff on that day', () => {
    set({ ...open, today: false, dayLabel: 'Tue 3 Nov', deadline: 'Orders close at 10:00 on Tue 3 Nov.' });

    fixture.detectChanges();

    expect(ring()).toBeNull();
    expect(words(stateWords())).toBe('Orders close at 10:00 on Tue 3 Nov');
  });

  it('given portions, when shown, then the total left, each category in words, the sold-out dishes and one bar split by category', () => {
    set(open);

    fixture.detectChanges();

    expect(words(portions()!)).toContain('30 of 60 portions left on this menu');
    expect(words(portions()!.querySelector('ul')!)).toBe('Soup 30 Main 0');
    expect(portions()!.textContent).toContain('2 dishes sold out');
    expect(segments().map(part => part.style.width)).toEqual(['50%', '0%']);
    expect(segments()[0].classList).toContain('bg-soup');
  });

  it('given one dish sold out, when shown, then it says dish in the singular', () => {
    set({ ...open, soldOut: 1 });

    fixture.detectChanges();

    expect(portions()!.textContent).toContain('1 dish sold out');
  });

  it('given nothing sold out, when shown, then no sold-out line shows', () => {
    set({ ...open, soldOut: 0 });

    fixture.detectChanges();

    expect(portions()!.textContent).not.toContain('sold out');
  });

  it('given a menu with no portions, when shown, then the portions block is left out', () => {
    set({ ...open, portions: [] });

    fixture.detectChanges();

    expect(portions()).toBeNull();
  });

  describe('with motion', () => {
    afterEach(() => vi.useRealTimers());

    it('given motion, when the band arrives, then the ring starts full and the bar empty, and both move to their values a frame later', () => {
      vi.useFakeTimers({ toFake: ['requestAnimationFrame', 'cancelAnimationFrame', 'performance'] });
      reduced.set(false);
      fixture = TestBed.createComponent(MenuHeroComponent);
      set({ heading: 'Today’s menu, Mon 2 Nov', ...open });

      fixture.detectChanges();
      const before = [arc().getAttribute('stroke-dashoffset'), segments()[0].style.width];
      vi.advanceTimersByTime(1000);
      fixture.detectChanges();

      expect(before).toEqual(['0', '0%']);
      expect(arc().getAttribute('stroke-dashoffset')).toBe('90');
      expect(segments()[0].style.width).toBe('50%');
      expect(portions()!.querySelector('.sr-only')!.textContent).toBe('30');
    });
  });
});
