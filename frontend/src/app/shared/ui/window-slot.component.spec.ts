import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { clearTranslations, loadTranslations } from '@angular/localize';
import { useLanguage } from '../../core/state/language.store';
import { WindowSlotComponent } from './window-slot.component';

@Component({
  imports: [WindowSlotComponent],
  template: `<button ccWindowSlot start="12:00:00" end="12:15:00" [capacity]="capacity()" [booked]="booked()" [selected]="selected()"></button>`
})
class HostComponent {
  readonly capacity = signal(20);
  readonly booked = signal(5);
  readonly selected = signal(false);
}

describe('WindowSlotComponent', () => {
  let fixture: ComponentFixture<HostComponent>;
  const button = () => fixture.nativeElement.querySelector('button') as HTMLButtonElement;

  beforeEach(() => {
    fixture = TestBed.createComponent(HostComponent);
  });

  it('given free places, when shown, then it shows the window, the places left and one mark per place', () => {
    fixture.detectChanges();

    expect(button().textContent).toContain('12:00 to 12:15');
    expect(button().textContent).toContain('15 left');
    expect(button().querySelectorAll('[aria-hidden="true"] > span').length).toBe(20);
    expect(button().disabled).toBe(false);
    expect(button().getAttribute('aria-pressed')).toBe('false');
  });

  it('given a full window, when shown, then it says Full and is disabled', () => {
    fixture.componentInstance.booked.set(20);

    fixture.detectChanges();

    expect(button().textContent).toContain('Full');
    expect(button().disabled).toBe(true);
  });

  it('given the chosen window, when shown, then it says it is pressed', () => {
    fixture.componentInstance.selected.set(true);

    fixture.detectChanges();

    expect(button().getAttribute('aria-pressed')).toBe('true');
  });

  it('given more places than marks fit, when shown, then it shows the count without marks', () => {
    fixture.componentInstance.capacity.set(40);

    fixture.detectChanges();

    expect(button().textContent).toContain('35 left');
    expect(button().querySelector('[aria-hidden="true"]')).toBeNull();
  });

  const romanian: [number, string][] = [[1, '1 loc'], [3, '3 locuri'], [20, '20 de locuri']];
  for (const [left, expected] of romanian) {
    it(`given the app in Romanian and ${left} place(s) left, when shown, then it reads "${expected}" (D57's plural forms)`, () => {
      loadTranslations({
        'slot.left.one': '{$count} loc',
        'slot.left.few': '{$count} locuri',
        'slot.left.other': '{$count} de locuri'
      });
      useLanguage('ro');
      fixture.componentInstance.capacity.set(left);
      fixture.componentInstance.booked.set(0);

      fixture.detectChanges();

      const text = button().textContent;
      useLanguage('en');
      clearTranslations();
      expect(text).toContain(expected);
    });
  }
});
