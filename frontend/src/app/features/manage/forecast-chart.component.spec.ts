import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ForecastChartComponent } from './forecast-chart.component';
import { forecast } from '../../../testing/api-fakes';
import { ForecastDay } from '../../core/models/api.models';

describe('ForecastChartComponent', () => {
  let fixture: ComponentFixture<ForecastChartComponent>;
  const columns = () => Array.from(fixture.nativeElement.querySelectorAll('[title]')) as HTMLElement[];
  const show = (days: ForecastDay[]) => {
    fixture = TestBed.createComponent(ForecastChartComponent);
    fixture.componentRef.setInput('days', days);
    fixture.detectChanges();
  };

  it('given five days, when shown, then each has a bar with its number and its date', () => {
    show(forecast().days);

    expect(columns().map(column => column.textContent!.trim())).toEqual(['412', '398', '377', '318', '455']);
    expect(fixture.nativeElement.textContent).toContain('Mon 9 Nov');
  });

  it('given the busiest day, when shown, then its bar is the tallest and still leaves room for its label', () => {
    show(forecast().days);

    const heights = columns().map(column => parseFloat((column.firstElementChild as HTMLElement).style.height));
    expect(Math.max(...heights)).toBe(heights[4]);
    expect(heights[4]).toBeLessThan(100);
  });

  it('given a point forecast, when shown, then no interval is drawn', () => {
    show(forecast().days);

    expect(columns()[0].children.length).toBe(2);
    expect(columns()[0].title).toBe('Tue 3 Nov: about 412 portions');
  });

  it('given an interval, when shown, then a whisker spans it and the tooltip names it', () => {
    show([{ date: '2026-11-03', portions: 400, lower: 350, upper: 460, dishes: [] }]);

    expect(columns()[0].children.length).toBe(3);
    expect(columns()[0].title).toBe('Tue 3 Nov: about 400 portions, likely 350 to 460');
  });

  it('given a day of zero portions, when shown, then its bar keeps a sliver', () => {
    show([{ date: '2026-11-03', portions: 0, lower: 0, upper: 0, dishes: [] }]);

    expect(parseFloat((columns()[0].firstElementChild as HTMLElement).style.height)).toBe(1);
  });
});
