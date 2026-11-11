import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DemandForecastComponent } from './demand-forecast.component';
import { forecast } from '../../../testing/api-fakes';

describe('DemandForecastComponent', () => {
  let fixture: ComponentFixture<DemandForecastComponent>;
  const text = () => fixture.nativeElement.textContent as string;
  const days = () => Array.from(fixture.nativeElement.querySelectorAll('li')) as HTMLElement[];

  beforeEach(() => {
    fixture = TestBed.createComponent(DemandForecastComponent);
  });

  it('given a baseline forecast, when shown, then each working day has its portions and the history it came from', () => {
    fixture.componentRef.setInput('forecast', forecast());

    fixture.detectChanges();

    expect(days().length).toBe(5);
    expect(days()[0].textContent).toContain('Tue 3 Nov');
    expect(days()[0].textContent).toContain('412');
    expect(text()).toContain('Baseline: the same weekday last week, from 20 working days of history (Mon 5 Oct to Fri 30 Oct).');
    expect(text()).toContain('Suggestion only. Stock is never changed automatically.');
  });

  it('given the baseline\'s point forecast, when shown, then no range is shown', () => {
    fixture.componentRef.setInput('forecast', forecast());

    fixture.detectChanges();

    expect(days()[0].textContent).not.toContain(' to ');
  });

  it('given an SSA forecast with an interval, when shown, then the model is named and the day shows its range', () => {
    fixture.componentRef.setInput('forecast', forecast({
      mode: 'ml', model: 'ssa-w10', days: [{ date: '2026-11-03', portions: 412, lower: 371, upper: 455 }]
    }));

    fixture.detectChanges();

    expect(text()).toContain('SSA model (ML.NET)');
    expect(days()[0].textContent).toContain('371 to 455');
  });

  it('given the menu date being built, when it is a forecast day, then only that day is marked', () => {
    fixture.componentRef.setInput('forecast', forecast());
    fixture.componentRef.setInput('selectedDate', '2026-11-05');

    fixture.detectChanges();

    const marked = days().filter(day => day.getAttribute('aria-current') === 'date');
    expect(marked.length).toBe(1);
    expect(marked[0].textContent).toContain('377');
    expect(marked[0].textContent).toContain('menu date');
  });

  it('given an error, when shown, then the message replaces the bars', () => {
    fixture.componentRef.setInput('error', 'Not enough order history for a forecast yet.');

    fixture.detectChanges();

    expect(text()).toContain('Not enough order history for a forecast yet.');
    expect(days().length).toBe(0);
  });

  it('given nothing loaded yet, when shown, then it says the forecast is loading', () => {
    fixture.detectChanges();

    expect(text()).toContain('Loading the forecast...');
  });
});
