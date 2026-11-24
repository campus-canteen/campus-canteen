import { ComponentFixture, TestBed } from '@angular/core/testing';
import { WindowLoadComponent } from './window-load.component';

describe('WindowLoadComponent', () => {
  let fixture: ComponentFixture<WindowLoadComponent>;
  const meter = () => fixture.nativeElement.querySelector('[role="meter"]') as HTMLElement;
  const show = (booked: number, capacity: number) => {
    fixture = TestBed.createComponent(WindowLoadComponent);
    fixture.componentRef.setInput('start', '12:15:00');
    fixture.componentRef.setInput('end', '12:30:00');
    fixture.componentRef.setInput('booked', booked);
    fixture.componentRef.setInput('capacity', capacity);
    fixture.detectChanges();
  };

  it('given 5 of 20 places booked, when shown, then it names the window, says 5 of 20 and fills a quarter of the bar', () => {
    show(5, 20);

    expect(fixture.nativeElement.textContent).toContain('12:15 to 12:30');
    expect(fixture.nativeElement.textContent).toContain('5 of 20');
    expect(meter().getAttribute('aria-valuetext')).toBe('5 of 20');
    expect((meter().firstElementChild as HTMLElement).style.width).toBe('25%');
  });

  it('given every place booked, when shown, then it says Full in words and the bar is full', () => {
    show(20, 20);

    expect(fixture.nativeElement.textContent).toContain('Full, 20');
    expect((meter().firstElementChild as HTMLElement).style.width).toBe('100%');
  });

  it('given a window without places, when shown, then the bar stays empty instead of dividing by zero', () => {
    show(0, 0);

    expect((meter().firstElementChild as HTMLElement).style.width).toBe('0%');
  });
});
