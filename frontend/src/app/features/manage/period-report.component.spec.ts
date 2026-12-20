import { ComponentFixture, TestBed } from '@angular/core/testing';
import { PeriodReportComponent } from './period-report.component';
import { SAVE_FILE } from '../../core/export/csv';
import { CHART_FACTORY, ChartHandle } from '../../shared/ui/charts/echarts';
import { periodReport, takings } from '../../../testing/api-fakes';
import { PERIOD_COLUMNS_MAX_DAYS } from './period-report.component';
import { CHART_KEY_PREFIX } from '../../core/state/chart-choice.store';
import { PeriodReportDay } from '../../core/models/api.models';
import { SavedFile, csvLines, recordSaves, words } from '../../../testing/dom';

// A period's report (route 30, step RP2): the totals as tiles with the no-show rate in words, the days with a menu as a
// line chart with their table, every dish's totals as a table; both tables exported under the period's dates.
describe('PeriodReportComponent', () => {
  let fixture: ComponentFixture<PeriodReportComponent>;
  let saved: SavedFile[];
  const all = (selector: string) => Array.from(fixture.nativeElement.querySelectorAll(selector) as NodeListOf<HTMLElement>);
  const rows = (table: string) => all(`table[${table}] tbody tr`).map(words);
  const kpis = () => all('cc-kpi').map(kpi => `${kpi.querySelector('p')!.textContent!.trim()} ${words(kpi.querySelector('[data-kpi-value]')!.parentElement!).replace(/^(\d+) \1/, '$1')}`);
  const exportButton = (section: string) => fixture.nativeElement.querySelector(`[aria-labelledby="${section}"] cc-export-csv button`) as HTMLButtonElement;
  const show = (report = periodReport()) => {
    fixture.componentRef.setInput('report', report);
    fixture.detectChanges();
  };

  let drawn: Record<string, unknown>[];
  const offered = () => all('[aria-labelledby="period-days-heading"] [role="radio"]').map(radio => radio.dataset['form']);
  const dayChart = () => fixture.nativeElement.querySelector('[aria-labelledby="period-days-heading"] cc-chart [role="img"]').getAttribute('aria-label');
  /** `count` days with a menu from 1 Oct on, every number 1. */
  const daysOf = (count: number): PeriodReportDay[] => Array.from({ length: count }, (_, index) =>
    ({ date: `2026-10-${String(index + 1).padStart(2, '0')}`, cooked: 1, ordered: 1, pickedUp: 1, noShow: 0, turnedAway: 0, leftover: 0, wasted: 0, noShowValue: 0, takings: takings() }));

  beforeEach(() => {
    saved = [];
    drawn = [];
    localStorage.clear();
    const fake = { setOption: (options: Record<string, unknown>) => drawn.push(options), resize: () => {}, dispose: () => {} } as unknown as ChartHandle;
    TestBed.configureTestingModule({
      providers: [{ provide: CHART_FACTORY, useValue: () => fake }, { provide: SAVE_FILE, useValue: recordSaves(saved) }]
    });
    fixture = TestBed.createComponent(PeriodReportComponent);
  });

  it('given a period, when shown, then its dates head it and its totals are tiles', () => {
    show();

    expect(fixture.nativeElement.querySelector('h2').textContent).toBe('Tue 27 Oct to Mon 2 Nov');
    expect(kpis()).toEqual(['Days with a menu 2', 'Cooked 45', 'Ordered 30 of 45', 'Picked up 24', 'No-show 2', 'Turned away 3', 'Wasted 17 of 45']);
  });

  it('given the API\'s no-show rate, when shown, then it is said as a percentage with one decimal', () => {
    show();

    expect(fixture.nativeElement.querySelector('[data-no-show-rate]').textContent).toBe('7.7\u00a0% of the portions picked up or missed were no-shows.');
  });

  it('given the API\'s waste rate, when shown, then it is said as a percentage with its parts and what the no-shows cost', () => {
    show();

    expect(fixture.nativeElement.querySelector('[data-waste-rate]').textContent).toBe(
      '37.8\u00a0% of the portions cooked were wasted (15 never ordered, 2 not collected). The no-shows were ordered at 25.00\u00a0RON.');
  });

  it('given nothing picked up or missed yet, when shown, then the rate is not said as 0 %', () => {
    const report = periodReport();

    show({ ...report, totals: { ...report.totals, pickedUp: 0, noShow: 0, noShowRate: 0 } });

    expect(fixture.nativeElement.querySelector('[data-no-show-rate]').textContent).toBe('No order was picked up or missed in this period yet.');
  });

  it('given two days, when shown, then the days offer Lines and Columns, Lines checked', () => {
    show();

    expect(offered()).toEqual(['lines', 'columns']);
    expect(all('[aria-labelledby="period-days-heading"] [role="radio"][aria-checked="true"]').map(radio => radio.dataset['form'])).toEqual(['lines']);
  });

  it('given two days, when Columns is chosen, then the three numbers stand side by side each day, with the same words', async () => {
    show();

    (fixture.nativeElement.querySelector('[data-form="columns"]') as HTMLButtonElement).click();
    fixture.detectChanges();
    await fixture.whenStable();

    // The days' chart has three series; the takings' bar, drawn beside it, two.
    const series = drawn.map(options => options['series'] as Record<string, unknown>[]).filter(parts => parts.length === 3).at(-1)!;
    expect(series.map(part => part['type'])).toEqual(['bar', 'bar', 'bar']);
    expect(dayChart()).toBe('Portions per day: Fri 30 Oct: cooked 25, ordered 18, picked up 16; Mon 2 Nov: cooked 20, ordered 12, picked up 8.');
    expect(localStorage.getItem(`${CHART_KEY_PREFIX}period-days`)).toBe('columns');
  });

  it(`given ${PERIOD_COLUMNS_MAX_DAYS} days, when shown, then Columns is still offered`, () => {
    show(periodReport({ days: daysOf(PERIOD_COLUMNS_MAX_DAYS) }));

    expect(offered()).toEqual(['lines', 'columns']);
  });

  it(`given more than ${PERIOD_COLUMNS_MAX_DAYS} days and Columns remembered, when shown, then there is no control and the days are lines`, () => {
    localStorage.setItem(`${CHART_KEY_PREFIX}period-days`, 'columns');

    show(periodReport({ days: daysOf(PERIOD_COLUMNS_MAX_DAYS + 1) }));

    expect(fixture.nativeElement.querySelector('[aria-labelledby="period-days-heading"] [role="radiogroup"]')).toBeNull();
    expect(dayChart()).toMatch(/^Portions per day: Thu 1 Oct: cooked 1/);
  });

  it('given days out of order, when shown, then the table and the chart run oldest first', () => {
    const report = periodReport();

    show({ ...report, days: [...report.days].reverse() });

    expect(rows('data-days')).toEqual([
      'Fri 30 Oct 25 18 16 2 3 7 9 25.00 RON 120.00 RON 90.50 RON 12.50 RON 25.00 RON',
      'Mon 2 Nov 20 12 8 0 0 8 8 0.00 RON 60.00 RON 40.00 RON 0.00 RON 0.00 RON'
    ].map(row => row.replaceAll(' RON', '\u00a0RON')));
    expect(fixture.nativeElement.querySelector('[aria-labelledby="period-days-heading"] cc-chart [role="img"]').getAttribute('aria-label')).toBe(
      'Portions per day: Fri 30 Oct: cooked 25, ordered 18, picked up 16; Mon 2 Nov: cooked 20, ordered 12, picked up 8.');
  });

  it('given the dishes, when shown, then each is a row by name with its category, days on the menu and totals, an unnamed one said so', () => {
    const report = periodReport();

    show({ ...report, dishes: [...report.dishes, { ...report.dishes[0], menuItemId: 'x', name: null, category: null }] });

    expect(rows('data-period-dishes')).toEqual([
      'Apple pie Dessert 1 15 9 7 1 0 6 7 12.50\u00a0RON – Not rated',
      'Tomato soup Soup 2 30 21 17 1 3 9 10 12.50\u00a0RON 67\u00a0% of 3\u00a0ratings',
      'Unnamed dish 2 30 21 17 1 3 9 10 12.50\u00a0RON 67\u00a0% of 3\u00a0ratings'
    ]);
  });

  it('given a dish nobody rated, when shown, then Liked is a dash a screen reader hears as Not rated, never 0 %', () => {
    show();

    const cell = all('table[data-period-dishes] tbody tr')[0].querySelector('[data-liked]')!;

    expect(cell.querySelector('[aria-hidden="true"]')!.textContent).toBe('–');
    expect(cell.querySelector('.sr-only')!.textContent).toBe('Not rated');
    expect(cell.textContent).not.toContain('%');
  });

  it('given one rating, a thumbs up, when shown, then Liked says 100 % of 1 rating, so it reads as one', () => {
    const report = periodReport();

    show({ ...report, dishes: [{ ...report.dishes[0], thumbsUp: 1, ratings: 1, likedShare: 1 }] });

    expect(all('[data-liked]')[0].textContent!.trim()).toBe('100\u00a0% of 1\u00a0rating');
  });

  it('given the Liked header, when shown, then it ends the dishes table', () => {
    show();

    expect(all('table[data-period-dishes] thead th').map(th => th.textContent!.trim()).at(-1)).toBe('Liked');
  });

  it('given the days, when their Export CSV is pressed, then the file is named after the period and holds the table', async () => {
    show();

    exportButton('period-days-heading').click();

    expect(saved[0].fileName).toBe('campuscanteen-period-days-2026-10-27-2026-11-02.csv');
    expect(await csvLines(saved[0])).toEqual([
      'Date,Cooked,Ordered,Picked up,No-show,Turned away,Leftover,Wasted,No-show value (RON),From wallets (RON),At the counter (RON),Refunded to wallets (RON),Kept from no-shows (RON)',
      '2026-10-30,25,18,16,2,3,7,9,25,120,90.5,12.5,25',
      '2026-11-02,20,12,8,0,0,8,8,0,60,40,0,0',
      ''
    ]);
  });

  it('given the dishes, when their Export CSV is pressed, then the file is named after the period and holds the table', async () => {
    show();

    exportButton('period-dishes-heading').click();

    expect(saved[0].fileName).toBe('campuscanteen-period-dishes-2026-10-27-2026-11-02.csv');
    expect(await csvLines(saved[0])).toEqual([
      'Dish,Category,Days on menu,Cooked,Ordered,Picked up,No-show,Turned away,Leftover,Wasted,No-show value (RON),Thumbs up,Ratings',
      'Apple pie,Dessert,1,15,9,7,1,0,6,7,12.5,0,0',
      'Tomato soup,Soup,2,30,21,17,1,3,9,10,12.5,2,3',
      ''
    ]);
  });

  it('given a period without a menu, when shown, then it says so with no tile, chart or export', () => {
    show(periodReport({
      days: [], dishes: [], totals: { daysWithMenu: 0, cooked: 0, ordered: 0, pickedUp: 0, noShow: 0, turnedAway: 0, noShowRate: 0, leftover: 0, wasted: 0, wasteRate: 0, noShowValue: 0, takings: takings() }
    }));

    expect(fixture.nativeElement.querySelector('[data-empty-period]').textContent).toContain('No menu was published in this period.');
    expect(all('cc-kpi')).toHaveLength(0);
    expect(all('cc-chart')).toHaveLength(0);
    expect(all('cc-export-csv')).toHaveLength(0);
  });
});
