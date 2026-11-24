import { Component, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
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
});
