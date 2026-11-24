import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ForecastPageComponent } from './forecast-page.component';
import { DemandForecast } from '../../core/models/api.models';
import { forecast, problem } from '../../../testing/api-fakes';

// The forecast page (UC-10): the next working days as bars and as a table, which forecaster answered, the note (R10).
describe('ForecastPageComponent', () => {
  let fixture: ComponentFixture<ForecastPageComponent>;
  let http: HttpTestingController;
  const text = () => fixture.nativeElement.textContent as string;
  const dishRows = () => Array.from(fixture.nativeElement.querySelectorAll('[data-per-dish] li') as NodeListOf<HTMLElement>)
    .map(item => Array.from(item.children).map(cell => cell.textContent!.replace(/\s+/g, ' ').trim()).join(' '));
  const rows = () => Array.from(fixture.nativeElement.querySelectorAll('tbody tr') as NodeListOf<HTMLElement>)
    .map(row => Array.from(row.children).map(cell => cell.textContent!.trim()));

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ForecastPageComponent);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  const answer = async (body: DemandForecast) => {
    const request = http.expectOne(r => r.url === '/api/v1/menu/forecast');
    expect(request.request.params.get('days')).toBe('5');
    request.flush(body);
    await fixture.whenStable();
  };

  it('given nothing yet, when opened, then it says the forecast is loading', () => {
    expect(text()).toContain('Loading the forecast.');
    http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
  });

  it('given a baseline forecast, when loaded, then the chart, the table, the forecaster, the history and the note show', async () => {
    await answer(forecast());

    expect(fixture.nativeElement.querySelector('cc-forecast-chart')).not.toBeNull();
    expect(text()).toContain('Portions per day, next 5 working days');
    expect(rows()[0]).toEqual(['Tue 3 Nov', '412', 'No range']);
    expect(text()).toContain('Baseline: the same weekday last week');
    expect(text()).toContain('20 working days, Mon 5 Oct to Fri 30 Oct');
    expect(text()).toContain('Suggestion only. Stock is never changed automatically.');
  });

  it('given an SSA forecast with intervals, when loaded, then the table gives each likely range', async () => {
    await answer(forecast({ mode: 'ml', model: 'ssa-w10', days: [{ date: '2026-11-03', portions: 400, lower: 350, upper: 460, dishes: [] }] }));

    expect(rows()).toEqual([['Tue 3 Nov', '400', '350 to 460']]);
    expect(text()).toContain('SSA model (ML.NET)');
  });

  it('given a published menu on a day, when loaded, then Per dish lists its dishes with their ranges (D45)', async () => {
    await answer(forecast({ days: [{ date: '2026-11-03', portions: 400, lower: 350, upper: 460, dishes: [
      { menuItemId: 'pie', name: 'Apple pie', portions: 150, lower: 131, upper: 172 },
      { menuItemId: 'soup', name: 'Tomato soup', portions: 250, lower: 219, upper: 288 }
    ] }] }));

    expect(dishRows()).toEqual(['Apple pie 150 (131 to 172)', 'Tomato soup 250 (219 to 288)']);
  });

  it('given a dish without a range, when loaded, then only its portions show', async () => {
    await answer(forecast({ days: [{ date: '2026-11-03', portions: 412, lower: 412, upper: 412, dishes: [
      { menuItemId: 'soup', name: 'Tomato soup', portions: 412, lower: 412, upper: 412 }
    ] }] }));

    expect(dishRows()).toEqual(['Tomato soup 412']);
  });

  it('given a day without a published menu, when loaded, then Per dish says so and links to Menus', async () => {
    await answer(forecast());

    const day = fixture.nativeElement.querySelector('[data-per-dish] article') as HTMLElement;
    expect(day.querySelector('h3')!.textContent).toBe('Tue 3 Nov');
    expect(day.querySelector('p')!.textContent!.replace(/\s+/g, ' ').trim()).toBe('No menu published yet. Menus shares out the total over the dishes you choose.');
    expect(day.querySelector('a')!.getAttribute('href')).toBe('/manage/menus');
  });

  it('given too little history, when loaded, then the API\'s refusal is explained', async () => {
    const refused = problem('Forecast.NotEnoughHistory', 422);
    http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(refused.body, refused.init);
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain('Not enough order history for a forecast yet');
    expect(fixture.nativeElement.querySelector('cc-forecast-chart')).toBeNull();
  });
});
