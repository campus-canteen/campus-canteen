import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ForecastPageComponent } from './forecast-page.component';
import { DemandForecast, ForecastAccuracy, ForecastBacktest } from '../../core/models/api.models';
import { SAVE_FILE } from '../../core/export/csv';
import { CHART_FACTORY, ChartHandle } from '../../shared/ui/charts/echarts';
import { forecast, forecastAccuracy, forecastBacktest, problem, settings } from '../../../testing/api-fakes';
import { answerRecentLikes, drainRecentLikes, ratedDish } from '../../../testing/recent-likes';

const PIE = { menuItemId: 'pie', name: 'Apple pie', portions: 150, lower: 131, upper: 172 };
const SOUP = { menuItemId: 'soup', name: 'Tomato soup', portions: 250, lower: 219, upper: 288 };

// The forecast page (UC-10, UI3): the next working days as columns with whiskers and as a table, Per dish as one
// table of dishes by day (D45), each exported as CSV, which forecaster answered, the note (R10); then how accurate it
// has been (route 31, D52, FA2) and which forecaster misses least (route 69, D73), each loaded on its own: their content
// is ForecastAccuracyComponent's and ForecastBacktestComponent's specs, their states are here. A spec that is not about
// the backtest leaves its request to the afterEach, which answers it as an empty state.
describe('ForecastPageComponent', () => {
  let fixture: ComponentFixture<ForecastPageComponent>;
  let http: HttpTestingController;
  let saved: { fileName: string; blob: Blob }[];
  const text = () => fixture.nativeElement.textContent as string;
  const words = (element: Element) => {
    const walker = element.ownerDocument.createTreeWalker(element, NodeFilter.SHOW_TEXT);
    const parts: string[] = [];
    while (walker.nextNode()) parts.push(walker.currentNode.textContent!.trim());
    return parts.filter(Boolean).join(' ');
  };
  const all = (selector: string) => Array.from(fixture.nativeElement.querySelectorAll(selector) as NodeListOf<HTMLElement>);
  const rows = (table: string) => all(`table[${table}] tbody tr`).map(words);
  const headers = (table: string) => all(`table[${table}] thead th`).map(words);
  const summary = () => fixture.nativeElement.querySelector('[aria-labelledby="chart-heading"] cc-chart [role="img"]').getAttribute('aria-label') as string;
  const accuracySection = () => fixture.nativeElement.querySelector('section[data-accuracy]') as HTMLElement;
  /** Presses *Plan* or *Accuracy*; the accuracy's two requests go out the first time it is shown. */
  const show = (view: 'Plan' | 'Accuracy') => {
    all('[role="group"] button').find(button => words(button) === view)!.click();
    fixture.detectChanges();
  };
  const answerAccuracy = async (body: ForecastAccuracy | { body: object | null; init: object } = forecastAccuracy()) => {
    show('Accuracy');
    const request = http.expectOne(r => r.url === '/api/v1/menu/forecast/accuracy');
    expect(request.request.params.get('days')).toBe('10');
    if ('init' in body) request.flush(body.body, body.init); else request.flush(body);
    await fixture.whenStable();
  };
  const backtestSection = () => fixture.nativeElement.querySelector('section[data-backtest]') as HTMLElement;
  const answerBacktest = async (body: ForecastBacktest | { body: object | null; init: object } = forecastBacktest()) => {
    const request = http.expectOne(r => r.url === '/api/v1/menu/forecast/backtest');
    expect(request.request.params.get('weeks')).toBe('6');
    if ('init' in body) request.flush(body.body, body.init); else request.flush(body);
    await fixture.whenStable();
  };
  const exportButton = (table: string) => all('cc-table-frame').find(frame => frame.querySelector(`table[${table}]`))!.closest('section')!.querySelector('cc-export-csv button') as HTMLButtonElement;

  beforeEach(() => {
    saved = [];
    localStorage.clear();
    const fake = { setOption: () => {}, resize: () => {}, dispose: () => {} } as unknown as ChartHandle;
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: CHART_FACTORY, useValue: () => fake },
        { provide: SAVE_FILE, useValue: (fileName: string, blob: Blob) => saved.push({ fileName, blob }) }
      ]
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ForecastPageComponent);
    fixture.detectChanges();
  });

  afterEach(() => {
    drainRecentLikes(http);
    const shortfall = problem('Forecast.NotEnoughHistory', 422);
    http.match(r => r.url === '/api/v1/menu/forecast/backtest' || r.url === '/api/v1/menu/forecast/accuracy').filter(request => !request.cancelled)
      .forEach(request => request.flush(shortfall.body, shortfall.init));
    http.verify();
  });

  const answer = async (body: DemandForecast) => {
    const request = http.expectOne(r => r.url === '/api/v1/menu/forecast');
    expect(request.request.params.get('days')).toBe('5');
    request.flush(body);
    await fixture.whenStable();
  };
  const twoDays = forecast({ mode: 'ml', days: [
    { date: '2026-11-03', portions: 400, lower: 350, upper: 460, dishes: [SOUP, PIE] },
    { date: '2026-11-04', portions: 380, lower: 380, upper: 380, dishes: [{ ...SOUP, portions: 380, lower: 380, upper: 380 }] }
  ] });

  it('given nothing yet, when opened, then it says the forecast is loading', () => {
    expect(text()).toContain('Loading the forecast.');
    show('Accuracy');
    expect(words(accuracySection())).toContain('Checking the forecast against past orders.');
    http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
  });

  it('given a baseline forecast, when loaded, then the chart, the table, the forecaster, the history and the note show', async () => {
    await answer(forecast());

    expect(summary()).toBe('Portions forecast per working day: Tue 3 Nov 412, Wed 4 Nov 398, Thu 5 Nov 377, Fri 6 Nov 318, Mon 9 Nov 455.');
    expect(text()).toContain('Portions per day, next 5 working days');
    expect(rows('data-days')[0]).toBe('Tue 3 Nov 412 No range');
    expect(text()).toContain('Baseline: the same weekday last week');
    expect(text()).toContain('20 working days, Mon 5 Oct to Fri 30 Oct');
    expect(text()).toContain('Suggestion only. Stock is never changed automatically.');
  });

  it('given an SSA forecast with intervals, when loaded, then the chart and the table give each likely range', async () => {
    await answer(forecast({ mode: 'ml', model: 'ssa-w10', days: [{ date: '2026-11-03', portions: 400, lower: 350, upper: 460, dishes: [] }] }));

    expect(summary()).toBe('Portions forecast per working day: Tue 3 Nov 400 (likely 350 to 460).');
    expect(rows('data-days')).toEqual(['Tue 3 Nov 400 350 to 460']);
    expect(text()).toContain('SSA model (ML.NET)');
  });

  it('given published menus, when loaded, then Per dish is one table of dishes by name and days, a dish not served marked', async () => {
    await answer(twoDays);

    expect(headers('data-dish-days')).toEqual(['Dish', 'Liked (30 days)', 'Tue 3 Nov', 'Wed 4 Nov']);
    expect(rows('data-dish-days')).toEqual([
      'Apple pie – Not rated 150 131 to 172 – Not on this menu',
      'Tomato soup – Not rated 250 219 to 288 380'
    ]);
    expect(fixture.nativeElement.querySelector('[data-unpublished]')).toBeNull();
  });

  describe('the last 30 days\' liked share (Sprint 8 item 4)', () => {
    const liked = (name: string) => all('table[data-dish-days] tbody tr').find(row => row.textContent!.includes(name))!.querySelector('[data-liked]')!;

    it('given the canteen\'s today, when opened, then route 30 is asked for the 30 days ending today', async () => {
      const request = answerRecentLikes(http, [], { today: '2026-11-02' });
      await answer(twoDays);

      expect(request.params.get('from')).toBe('2026-10-04');
      expect(request.params.get('to')).toBe('2026-11-02');
    });

    it('given a rated dish and an unrated one, when loaded, then Per dish shows the share and count beside the first and the dash beside the second', async () => {
      answerRecentLikes(http, [ratedDish('soup', 0.62, 899)]);
      await answer(twoDays);

      expect(liked('Tomato soup').textContent!.trim()).toBe('62\u00a0% of 899\u00a0ratings');
      expect(words(liked('Apple pie'))).toBe('– Not rated');
    });

    it('given ratings, when loaded, then the forecast\'s numbers and its export are the same as without them (R10)', async () => {
      answerRecentLikes(http, [ratedDish('soup', 0.62, 899), ratedDish('pie', 0.88, 120)]);
      await answer(twoDays);

      exportButton('data-dish-days').click();

      expect(rows('data-days')).toEqual(['Tue 3 Nov 400 350 to 460', 'Wed 4 Nov 380 No range']);
      expect((await saved[0].blob.text()).split('\r\n')[0]).toBe('Date,Dish,Portions,Likely low,Likely high');
    });

    it('given route 30 fails, when it answers, then Per dish still shows every dish with the dash and no message', async () => {
      await answer(twoDays);

      http.expectOne('/api/v1/canteen/settings').flush(settings());
      http.expectOne(r => r.url === '/api/v1/reports/period').flush(null, { status: 500, statusText: 'Server Error' });
      fixture.detectChanges();

      expect(rows('data-dish-days')).toHaveLength(2);
      expect(words(liked('Tomato soup'))).toBe('– Not rated');
      expect(fixture.nativeElement.querySelector('[role="alert"]')).toBeNull();
    });
  });

  it('given some days without a menu, when loaded, then their columns say so and a sentence names them with a link to Menus', async () => {
    await answer(forecast({ days: [
      { date: '2026-11-03', portions: 400, lower: 400, upper: 400, dishes: [SOUP] },
      { date: '2026-11-04', portions: 398, lower: 398, upper: 398, dishes: [] },
      { date: '2026-11-05', portions: 377, lower: 377, upper: 377, dishes: [] }
    ] }));

    expect(headers('data-dish-days')).toEqual(['Dish', 'Liked (30 days)', 'Tue 3 Nov', 'Wed 4 Nov No menu yet', 'Thu 5 Nov No menu yet']);
    const sentence = fixture.nativeElement.querySelector('[data-unpublished]') as HTMLElement;
    expect(words(sentence)).toBe('No menu published yet for Wed 4 Nov, Thu 5 Nov. Menus shares out the total over the dishes you choose.');
    expect(sentence.querySelector('a')!.getAttribute('href')).toBe('/manage/menus');
  });

  it('given no published menu at all, when loaded, then Per dish has the sentence and no table', async () => {
    await answer(forecast());

    expect(words(fixture.nativeElement.querySelector('[data-unpublished]'))).toContain('No menu published yet for Tue 3 Nov, Wed 4 Nov, Thu 5 Nov, Fri 6 Nov, Mon 9 Nov.');
    expect(fixture.nativeElement.querySelector('table[data-dish-days]')).toBeNull();
  });

  it('given a forecast, when the days\' Export CSV is pressed, then the file of the range holds each day with its range', async () => {
    await answer(twoDays);

    exportButton('data-days').click();

    expect(saved[0].fileName).toBe('campuscanteen-forecast-2026-11-03-2026-11-04.csv');
    expect((await saved[0].blob.text()).split('\r\n')).toEqual([
      'Date,Portions,Likely low,Likely high', '2026-11-03,400,350,460', '2026-11-04,380,380,380', ''
    ]);
  });

  it('given published menus, when Per dish\'s Export CSV is pressed, then the file has a row per day and dish, by day then name', async () => {
    await answer(twoDays);

    exportButton('data-dish-days').click();

    expect(saved[0].fileName).toBe('campuscanteen-forecast-per-dish-2026-11-03-2026-11-04.csv');
    expect((await saved[0].blob.text()).split('\r\n')).toEqual([
      'Date,Dish,Portions,Likely low,Likely high',
      '2026-11-03,Apple pie,150,131,172',
      '2026-11-03,Tomato soup,250,219,288',
      '2026-11-04,Tomato soup,380,380,380',
      ''
    ]);
  });

  it('given too little history, when loaded, then the API\'s refusal is explained with its numbers', async () => {
    const refused = problem('Forecast.NotEnoughHistory', 422, 'The forecast needs at least 5 working days of orders; there are 2.');
    http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(refused.body, refused.init);
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent.trim())
      .toBe('Not enough order history for a forecast yet. It needs at least 5 working days with orders; so far: 2.');
    expect(fixture.nativeElement.querySelector('cc-chart')).toBeNull();
  });

  it('given the accuracy, when loaded, then its section shows it under its heading', async () => {
    await answerAccuracy();
    http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());

    expect(accuracySection().querySelector('h2')!.textContent).toBe('How accurate it has been');
    expect(words(accuracySection().querySelector('[data-accuracy-summary]')!)).toContain('off by 6.3 portions a day on average');
  });

  it('given too few days with orders to check, when loaded, then the section is an empty state with the API\'s count', async () => {
    http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
    await answerAccuracy(problem('Forecast.NotEnoughHistory', 422, 'The forecast needs at least 10 working days of orders; there are 3.'));

    expect(words(accuracySection().querySelector('[data-accuracy-short]')!)).toBe('Not enough days with orders to check it yet. It needs at least 10 working days with orders; so far: 3.');
    expect(accuracySection().querySelector('[role="alert"]')).toBeNull();
    expect(accuracySection().querySelector('cc-forecast-accuracy')).toBeNull();
    show('Plan');
    expect(text()).toContain('History read');
  });

  it('given the accuracy refused otherwise, when loaded, then the section says so and the forecast still shows', async () => {
    http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
    await answerAccuracy({ body: null, init: { status: 500, statusText: 'Server Error' } });

    expect(accuracySection().querySelector('[role="alert"]')!.textContent).toBe('How accurate the forecast has been could not be loaded.');
    show('Plan');
    expect(text()).toContain('History read');
  });

  it('given the forecast refused, when the accuracy loads, then the accuracy still shows', async () => {
    const refused = problem('Forecast.NotEnoughHistory', 422);
    http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(refused.body, refused.init);
    await answerAccuracy();

    expect(accuracySection().querySelector('cc-forecast-accuracy')).not.toBeNull();
  });

  it('given the page opened, when Accuracy is shown twice, then planning shows first and its two requests go out once, then', async () => {
    await answer(forecast());
    const before = [accuracySection(), backtestSection(), ...http.match(r => r.url.includes('/forecast/'))];

    await answerAccuracy();
    show('Plan');
    show('Accuracy');

    expect(before).toEqual([null, null]);
    expect(http.match(r => r.url === '/api/v1/menu/forecast/accuracy')).toHaveLength(0);
    expect(accuracySection().querySelector('cc-forecast-accuracy')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('[data-per-dish]')).toBeNull();
  });

  it('given nothing yet, when Accuracy is shown, then the backtest section says it is comparing', () => {
    show('Accuracy');
    expect(backtestSection().querySelector('h2')!.textContent).toBe('Which forecaster misses least');
    expect(words(backtestSection())).toContain('Comparing the forecasters on past weeks.');
    http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
    http.expectOne(r => r.url === '/api/v1/menu/forecast/accuracy').flush(forecastAccuracy());
  });

  it('given the backtest, when loaded, then its section shows the forecasters compared', async () => {
    await answer(forecast());
    await answerAccuracy();
    await answerBacktest();

    expect(backtestSection().querySelector('cc-forecast-backtest')).not.toBeNull();
    expect(words(backtestSection().querySelector('[data-backtest-summary]')!)).toBe('The forecaster served now missed least over these weeks.');
  });

  it('given too few weeks with orders to compare, when loaded, then the backtest is an empty state with the API\'s count', async () => {
    await answer(forecast());
    await answerAccuracy();
    await answerBacktest(problem('Forecast.NotEnoughHistory', 422, 'The forecast needs at least 10 working days of orders; there are 5.'));

    expect(words(backtestSection().querySelector('[data-backtest-short]')!)).toBe('Not enough weeks with orders to compare yet. It needs at least 10 working days with orders; so far: 5.');
    expect(backtestSection().querySelector('[role="alert"]')).toBeNull();
    expect(backtestSection().querySelector('cc-forecast-backtest')).toBeNull();
  });

  it('given the backtest refused otherwise, when loaded, then its section says so and the accuracy still shows', async () => {
    await answer(forecast());
    await answerAccuracy();
    await answerBacktest({ body: null, init: { status: 500, statusText: 'Server Error' } });

    expect(backtestSection().querySelector('[role="alert"]')!.textContent).toBe('The forecasters\' comparison could not be loaded.');
    expect(accuracySection().querySelector('cc-forecast-accuracy')).not.toBeNull();
  });

  it('given the forecast and the accuracy refused, when the backtest loads, then the backtest still shows', async () => {
    const refused = problem('Forecast.NotEnoughHistory', 422);
    http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(refused.body, refused.init);
    await answerAccuracy(refused);
    await answerBacktest();

    expect(backtestSection().querySelector('cc-forecast-backtest')).not.toBeNull();
  });

  describe('each chart\'s form, the viewer\'s (D54, CH3)', () => {
    const choose = (section: string, form: string) => {
      (fixture.nativeElement.querySelector(`[aria-labelledby="${section}"] [data-form="${form}"]`) as HTMLButtonElement).click();
      fixture.detectChanges();
    };
    const offered = (section: string) => all(`[aria-labelledby="${section}"] [role="radio"]`).map(radio => radio.dataset['form']);
    const legend = () => all('[aria-labelledby="chart-heading"] cc-chart li').map(words);

    it('given a forecast and its accuracy, when loaded, then the days offer columns or a line and the accuracy lines, columns or the difference', async () => {
      await answer(twoDays);

      expect(offered('chart-heading')).toEqual(['columns', 'line']);
      await answerAccuracy();
      expect(offered('accuracy-heading')).toEqual(['lines', 'columns', 'difference']);
    });

    it('given the backtest, when loaded, then it offers lines or columns', async () => {
      await answer(forecast());
      await answerAccuracy();
      await answerBacktest();

      expect(offered('backtest-heading')).toEqual(['lines', 'columns']);
    });

    it('given an SSA forecast, when Line is chosen, then the days are a line whose likely range is a band, said as the columns say it', async () => {
      await answer(twoDays);

      choose('chart-heading', 'line');

      expect(summary()).toBe('Portions forecast per working day: Tue 3 Nov: portions 400 (likely 350 to 460); Wed 4 Nov: portions 380.');
      expect(legend()).toEqual(['Portions', 'Likely range']);
    });

    it('given the baseline\'s forecast, which has no range, when Line is chosen, then the line has no band', async () => {
      await answer(forecast());

      choose('chart-heading', 'line');

      expect(summary()).toBe('Portions forecast per working day: Tue 3 Nov: portions 412; Wed 4 Nov: portions 398; Thu 5 Nov: portions 377; Fri 6 Nov: portions 318; Mon 9 Nov: portions 455.');
      expect(legend()).toEqual([]);
    });

    it('given too little history to check, when loaded, then the accuracy offers no form, since it has no chart', async () => {
      http.expectOne(r => r.url === '/api/v1/menu/forecast').flush(forecast());
      await answerAccuracy(problem('Forecast.NotEnoughHistory', 422));

      expect(offered('accuracy-heading')).toEqual([]);
    });
  });
});
