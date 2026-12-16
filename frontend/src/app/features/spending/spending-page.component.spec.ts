import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { SPENDING_CHART_ID, SpendingPageComponent, averagePerOrder } from './spending-page.component';
import { SpendingDish, SpendingMonth, StudentSpending } from '../../core/models/api.models';
import { CHART_KEY_PREFIX } from '../../core/state/chart-choice.store';
import { CHART_FACTORY, ChartHandle } from '../../shared/ui/charts/echarts';
import { ChartThemeStore, chartTheme } from '../../shared/ui/charts/chart-theme';
import { problem, settings, spending } from '../../../testing/api-fakes';
import { cellWords, words } from '../../../testing/dom';

/** A chart's options as plain data: a spec reads only the keys it checks. */
type Plain = Record<string, unknown>;

const SOUP = '0195d000-0000-7000-8000-00000000a001';
const PIE = '0195d000-0000-7000-8000-00000000a002';
const GONE = '0195d000-0000-7000-8000-00000000a003';

/** The two plain series' colours, each its own, so a spec can tell which tone a mark took. */
const WALLET_COLOUR = 'rgb(7, 7, 7)';
const COUNTER_COLOUR = 'rgb(8, 8, 8)';
const theme = chartTheme(name => ({ 'chart-1': '7 7 7', 'chart-2': '8 8 8' } as Record<string, string>)[name] ?? '');

/** The period `settings()`' today (Mon 2 Nov 2026) opens the page on: the six calendar months up to it. */
const FROM = '2026-06-01';
const TO = '2026-11-02';

const MONTH_NAMES = ['Jun 2026', 'Jul 2026', 'Aug 2026', 'Sept 2026', 'Oct 2026', 'Nov 2026'];
const STACKED_WORDS = 'Paid per month: Jun 2026: by wallet 0, at the counter 0; Jul 2026: by wallet 0, at the counter 0; '
  + 'Aug 2026: by wallet 0, at the counter 0; Sept 2026: by wallet 25, at the counter 0; Oct 2026: by wallet 37.5, at the counter 25; '
  + 'Nov 2026: by wallet 0, at the counter 12.5.';
const LINE_WORDS = 'Paid per month: Jun 2026: total 0; Jul 2026: total 0; Aug 2026: total 0; Sept 2026: total 25; Oct 2026: total 62.5; Nov 2026: total 12.5.';

const zeros = (month: string): SpendingMonth => ({ month, total: 0, wallet: 0, atCounter: 0, orders: 0 });
/** What the API answers when no order counts: every month of the period, each as zeros. */
const nothingPaid = () => spending({ total: 0, wallet: 0, atCounter: 0, orders: 0, months: spending().months.map(month => zeros(month.month)), topDishes: [] });

// The student's spending (route 55, UC-40, R38): the six calendar months up to the canteen's today on open, another
// period on Show spending; the totals as tiles, the months as a chart in the viewer's form with the same numbers in a
// table, the dishes as a table; one empty box when no order counts; the API's refusals in the UI's words.
describe('SpendingPageComponent', () => {
  let fixture: ComponentFixture<SpendingPageComponent>;
  let http: HttpTestingController;
  let drawn: Plain[];

  const page = () => fixture.nativeElement as HTMLElement;
  const all = (selector: string) => Array.from(page().querySelectorAll<HTMLElement>(selector));
  /** Text with every run of whitespace, the no-break space of an amount included, as one plain space. */
  const plain = (text: string) => text.replace(/\s+/g, ' ').trim();
  const field = (name: 'from' | 'to') => page().querySelector<HTMLInputElement>(`input[name="${name}"]`)!;
  const form = () => page().querySelector<HTMLFormElement>('form[data-spending-period]')!;
  const submit = () => form().querySelector<HTMLButtonElement>('button[type="submit"]')!;
  /** The button as a person meets it: its words, whether the browser disables it (no dates), whether it only waits (aria-disabled). */
  const button = () => ({ text: submit().textContent!.trim(), disabled: submit().disabled, waiting: submit().getAttribute('aria-disabled') });
  const intro = () => page().querySelector('h1 + p')!.textContent!;
  const alert = () => page().querySelector('[role="alert"]');
  const loadingBox = () => page().querySelector('[data-spending-loading]');
  const emptyBox = () => page().querySelector('[data-empty-spending]');
  /** A tile as its label, the figure on screen and the figure a screen reader gets. */
  const tile = (name: string) => {
    const item = page().querySelector(`li[data-kpi="${name}"]`)!;
    return [item.querySelector('p')!.textContent!.trim(), item.querySelector('[data-kpi-value]')!.textContent!.trim(), item.querySelector('.sr-only')!.textContent!].map(plain);
  };
  const headers = (table: string) => cellWords(page().querySelector(`table[${table}] thead tr`)!, 'th');
  const rows = (table: string) => all(`table[${table}] tbody tr`).map(row => cellWords(row).map(plain));
  const summary = () => page().querySelector('[aria-labelledby="spending-months-heading"] cc-chart [role="img"]')!.getAttribute('aria-label');
  const legend = () => all('[aria-labelledby="spending-months-heading"] cc-chart [data-legend] li').map(words);
  const offered = () => all('[aria-labelledby="spending-months-heading"] [role="radio"]').map(radio => radio.dataset['form']);
  const checked = () => all('[aria-labelledby="spending-months-heading"] [role="radio"][aria-checked="true"]').map(radio => radio.dataset['form']);
  const series = () => drawn.at(-1)!['series'] as Plain[];
  const axis = (which: 'xAxis' | 'yAxis') => drawn.at(-1)![which] as Plain;
  const colours = () => series().map(part => (part['itemStyle'] as Plain)['color']);

  const spendingRequest = (from: string, to: string): TestRequest => {
    const request = http.expectOne(r => r.url === '/api/v1/me/spending');
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('from')).toBe(from);
    expect(request.request.params.get('to')).toBe(to);
    return request;
  };
  /** Lets what was answered reach the page: the fields' values, the chart's draw. */
  const render = async () => {
    await fixture.whenStable();
    fixture.detectChanges();
  };
  /** The page as it opens: the canteen's clock, then the default period's spending. */
  const open = async (body: StudentSpending = spending()) => {
    http.expectOne('/api/v1/canteen/settings').flush(settings());
    spendingRequest(FROM, TO).flush(body);
    await render();
  };
  const type = (name: 'from' | 'to', value: string) => {
    field(name).value = value;
    field(name).dispatchEvent(new Event('input'));
    fixture.detectChanges();
  };
  /** Types a period and presses the button, as a person does. */
  const show = (from: string, to: string) => {
    type('from', from);
    type('to', to);
    submit().click();
    fixture.detectChanges();
  };
  const choose = async (chartForm: string) => {
    page().querySelector<HTMLButtonElement>(`[aria-labelledby="spending-months-heading"] [data-form="${chartForm}"]`)!.click();
    fixture.detectChanges();
    await render();
  };

  beforeEach(async () => {
    drawn = [];
    localStorage.clear();
    const fake = { setOption: (options: Plain) => drawn.push(options), resize: () => {}, dispose: () => {} } as unknown as ChartHandle;
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(), provideHttpClientTesting(), { provide: CHART_FACTORY, useValue: () => fake },
        { provide: ChartThemeStore, useValue: { theme: signal(theme) } }
      ]
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(SpendingPageComponent);
    fixture.detectChanges();
    // The form wires its fields a microtask after the first render: from here a typed date reaches the page. (This
    // resolves with the clock's request still open.)
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  describe('opening', () => {
    it('given nothing answered yet, when shown, then it says the spending is loading, the button waits and nothing is asked before the clock', async () => {
      const box = loadingBox();
      const before = { text: box?.textContent, role: box?.getAttribute('role'), button: submit().textContent!.trim(), disabled: submit().disabled };
      const asked = http.match(r => r.url === '/api/v1/me/spending').length;

      await open();

      expect(before).toEqual({ text: 'Loading your spending…', role: 'status', button: 'Loading', disabled: true });
      expect(asked).toBe(0);
      expect(loadingBox()).toBeNull();
    });

    it('given nothing answered yet, when shown, then no tile, chart, table or empty box shows, and the page\'s own numbers are empty', async () => {
      const shown = all('cc-kpi, cc-chart, table, [data-empty-spending], [role="alert"]').length;
      const own = { months: fixture.componentInstance.months(), dishes: fixture.componentInstance.dishes(), average: fixture.componentInstance.average(), sentence: fixture.componentInstance.sentence() };

      await open();

      expect(shown).toBe(0);
      expect(own).toEqual({ months: [], dishes: [], average: 0, sentence: '' });
    });

    it('given the canteen\'s today, when the clock answers, then the six calendar months up to it are asked for and still loading', async () => {
      http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-02' }));
      fixture.detectChanges();

      const request = spendingRequest('2026-06-01', '2026-11-02');
      const loading = loadingBox() !== null;
      const waiting = button();
      request.flush(spending());
      await render();

      expect(loading).toBe(true);
      expect(waiting).toEqual({ text: 'Loading', disabled: false, waiting: 'true' });
      expect([field('from').value, field('to').value]).toEqual(['2026-06-01', '2026-11-02']);
    });

    // 29 Feb 2024 is behind every clock a test can run on: a page that read the browser's date would ask for other days.
    it('given a canteen today that is not the machine\'s date, when the clock answers, then the period runs up to the canteen\'s today, never the browser\'s', async () => {
      http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2024-02-29' }));

      spendingRequest('2023-09-01', '2024-02-29').flush(spending({ from: '2023-09-01', to: '2024-02-29' }));
      await render();

      expect([field('from').value, field('to').value]).toEqual(['2023-09-01', '2024-02-29']);
    });

    it('given a January today, when the clock answers, then the period starts in the year before', async () => {
      http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2027-01-31' }));

      spendingRequest('2026-08-01', '2027-01-31').flush(spending({ from: '2026-08-01', to: '2027-01-31' }));
      await render();

      expect([field('from').value, field('to').value]).toEqual(['2026-08-01', '2027-01-31']);
    });

    const typedEarly: [string, [string, string], [string, string]][] = [
      ['both dates', ['2026-01-01', '2026-01-31'], ['2026-01-01', '2026-01-31']],
      ['only the first day', ['2026-10-01', ''], ['2026-10-01', '2026-11-02']],
      ['only the last day', ['', '2026-09-30'], ['2026-06-01', '2026-09-30']]
    ];
    for (const [what, [from, to], [askedFrom, askedTo]] of typedEarly) {
      it(`given ${what} typed before the clock answers, when it answers, then what was typed is kept and asked for`, async () => {
        type('from', from);
        type('to', to);

        http.expectOne('/api/v1/canteen/settings').flush(settings());
        spendingRequest(askedFrom, askedTo).flush(spending({ from: askedFrom, to: askedTo }));
        await render();

        expect([field('from').value, field('to').value]).toEqual([askedFrom, askedTo]);
      });
    }
  });

  describe('a period with orders', () => {
    it('given the spending, when shown, then the page is headed Spending and the loading box and the empty box are gone', async () => {
      await open();

      expect(page().querySelector('h1')!.textContent).toBe('Spending');
      expect(loadingBox()).toBeNull();
      expect(emptyBox()).toBeNull();
      expect(alert()).toBeNull();
      expect(button()).toEqual({ text: 'Show spending', disabled: false, waiting: null });
    });

    it('given the page, when shown, then the intro says a lunch counts on its own day and one paid ahead shows once the last day reaches it', async () => {
      await open();

      expect(intro()).toBe('What you paid for your lunches, each counted on the day of the lunch, not the day you ordered it. '
        + 'An order paid from your wallet counts as soon as you place it, one paid at the counter once you pick it up. '
        + 'A lunch paid ahead shows when the period’s last day reaches its day.');
    });

    it('given the spending, when shown, then three tiles give the total, the orders and the average per order', async () => {
      await open();

      expect(page().querySelector('ul[aria-label="Your spending in numbers"]')).not.toBeNull();
      expect(all('li[data-kpi]').map(item => item.dataset['kpi'])).toEqual(['total', 'orders', 'average']);
      expect(tile('total')).toEqual(['Paid in all', '100.00 RON', '100.00 RON']);
      expect(tile('orders')).toEqual(['Orders', '4', '4']);
      expect(tile('average')).toEqual(['Average per order', '25.00 RON', '25.00 RON']);
    });

    it('given an amount on a tile, when shown, then a no-break space joins the number to RON', async () => {
      await open();

      expect(page().querySelector('li[data-kpi="total"] [data-kpi-value]')!.textContent!.trim()).toBe('100.00 RON');
    });

    it('given a total that does not divide by the orders, when shown, then the average is to the cent', async () => {
      await open(spending({ total: 100, orders: 3 }));

      expect(tile('average')).toEqual(['Average per order', '33.33 RON', '33.33 RON']);
    });

    it('given a total whose average ends on half a cent, when shown, then the half cent rounds up', async () => {
      await open(spending({ total: 4.35, orders: 2 }));

      expect(tile('average')).toEqual(['Average per order', '2.18 RON', '2.18 RON']);
    });

    it('given the spending, when shown, then a sentence says the total and how it was paid', async () => {
      await open();

      expect(page().querySelector('[data-spending-sentence]')!.textContent).toBe(
        '100.00 RON paid: 62.50 RON from your wallet and 37.50 RON at the counter.');
    });

    it('given the spending, when shown, then every month is a row with its total, its two ways of paying and its orders, a month of nothing as zeros', async () => {
      await open();

      expect(page().querySelector('[role="region"][aria-label="Paid per month"] table[data-months]')).not.toBeNull();
      expect(headers('data-months')).toEqual(['Month', 'Total', 'By wallet', 'At the counter', 'Orders']);
      expect(rows('data-months')).toEqual([
        ['Jun 2026', '0.00 RON', '0.00 RON', '0.00 RON', '0'],
        ['Jul 2026', '0.00 RON', '0.00 RON', '0.00 RON', '0'],
        ['Aug 2026', '0.00 RON', '0.00 RON', '0.00 RON', '0'],
        ['Sept 2026', '25.00 RON', '25.00 RON', '0.00 RON', '1'],
        ['Oct 2026', '62.50 RON', '37.50 RON', '25.00 RON', '2'],
        ['Nov 2026', '12.50 RON', '0.00 RON', '12.50 RON', '1']
      ]);
      expect(all('table[data-months] tbody tr').map(row => row.dataset['month'])).toEqual(['2026-06', '2026-07', '2026-08', '2026-09', '2026-10', '2026-11']);
    });

    it('given a month\'s row, when read cell by cell, then each number is the cell the page names it', async () => {
      await open();

      const october = page().querySelector('tr[data-month="2026-10"]')!;
      expect(['total', 'wallet', 'atCounter'].map(money => plain(october.querySelector(`[data-money="${money}"]`)!.textContent!))).toEqual(['62.50 RON', '37.50 RON', '25.00 RON']);
      expect(october.querySelector('[data-orders]')!.textContent).toBe('2');
    });

    it('given the dishes, when shown, then each is a row with its portions and the money paid for it', async () => {
      await open(spending({ topDishes: [{ menuItemId: SOUP, name: 'Tomato soup', portions: 5, amount: 62.5 }, { menuItemId: PIE, name: 'Apple pie', portions: 3, amount: 37.5 }] }));

      const section = page().querySelector('section[data-spending-dishes]')!;
      expect(section.querySelector('h2')!.textContent).toBe('Dishes you paid most for');
      expect(section.querySelector('[role="region"][aria-label="Dishes you paid most for"] table[data-top-dishes]')).not.toBeNull();
      expect(headers('data-top-dishes')).toEqual(['Dish', 'Portions', 'Amount']);
      expect(rows('data-top-dishes')).toEqual([['Tomato soup', '5', '62.50 RON'], ['Apple pie', '3', '37.50 RON']]);
      expect(all('table[data-top-dishes] tbody tr').map(row => row.dataset['dish'])).toEqual([SOUP, PIE]);
    });

    it('given a dish the canteen no longer stores, when shown, then its row says so instead of a name', async () => {
      await open(spending({ topDishes: [{ menuItemId: GONE, name: null, portions: 2, amount: 25 }] }));

      expect(rows('data-top-dishes')).toEqual([['A dish no longer offered', '2', '25.00 RON']]);
    });

    it('given the API\'s months and dishes in another order, when shown, then the months run oldest first and the dishes by the money paid, highest first', async () => {
      const answer = spending();
      const months = [...answer.months].reverse();
      const topDishes: SpendingDish[] = [
        { menuItemId: GONE, name: null, portions: 9, amount: 5 },
        { menuItemId: SOUP, name: 'Tomato soup', portions: 1, amount: 60 },
        { menuItemId: PIE, name: 'Apple pie', portions: 4, amount: 35 }
      ];

      await open({ ...answer, months, topDishes });

      expect(rows('data-months').map(([month]) => month)).toEqual(MONTH_NAMES);
      expect(summary()).toBe(STACKED_WORDS);
      expect(rows('data-top-dishes')).toEqual([['Tomato soup', '1', '60.00 RON'], ['Apple pie', '4', '35.00 RON'], ['A dish no longer offered', '9', '5.00 RON']]);
    });

    // The answer reaches the page by reference: a sort in place would reorder what the API sent (a signal's value is replaced, never changed).
    it('given the API\'s months and dishes in another order, when shown, then the answer itself is left as the API sent it', async () => {
      const answer = spending();
      const months = [...answer.months].reverse();
      const topDishes: SpendingDish[] = [
        { menuItemId: GONE, name: null, portions: 9, amount: 5 },
        { menuItemId: SOUP, name: 'Tomato soup', portions: 1, amount: 60 },
        { menuItemId: PIE, name: 'Apple pie', portions: 4, amount: 35 }
      ];

      await open({ ...answer, months, topDishes });

      expect(months.map(month => month.month)).toEqual(['2026-11', '2026-10', '2026-09', '2026-08', '2026-07', '2026-06']);
      expect(topDishes.map(dish => dish.menuItemId)).toEqual([GONE, SOUP, PIE]);
    });

    it('given the spending, when looking for an export, then the page offers no CSV (exports are the staff\'s, D51)', async () => {
      await open();

      expect(page().querySelector('cc-export-csv')).toBeNull();
      expect(all('button, a').filter(control => /csv|export|download/i.test(words(control)))).toEqual([]);
    });
  });

  describe('the months\' chart, in the viewer\'s form (D54)', () => {
    it('given six months, when shown, then Stacked, Side by side and Line are offered, Stacked checked', async () => {
      await open();

      expect(page().querySelector('#spending-months-heading')!.textContent).toBe('By month');
      expect(offered()).toEqual(['stacked', 'side-by-side', 'line']);
      expect(checked()).toEqual(['stacked']);
    });

    it('given the default form, when drawn, then each month is one bar split into wallet and counter, in the two plain tones, the months down the side', async () => {
      await open();

      expect(series().map(part => [part['type'], part['name'], part['stack']])).toEqual([['bar', 'By wallet', 'total'], ['bar', 'At the counter', 'total']]);
      expect(series().map(part => part['data'])).toEqual([[0, 0, 0, 25, 37.5, 0], [0, 0, 0, 0, 25, 12.5]]);
      expect(colours()).toEqual([WALLET_COLOUR, COUNTER_COLOUR]);
      expect([axis('yAxis')['type'], axis('yAxis')['data'], axis('xAxis')['type']]).toEqual(['category', MONTH_NAMES, 'value']);
      expect(summary()).toBe(STACKED_WORDS);
      expect(legend()).toEqual(['By wallet', 'At the counter']);
    });

    it('given the months, when Side by side is chosen, then the two ways are bars beside each other per month, each with its value at its tip, with the stacked bar\'s words', async () => {
      await open();

      await choose('side-by-side');

      expect(checked()).toEqual(['side-by-side']);
      expect(series().map(part => [part['type'], part['name'], part['stack']])).toEqual([['bar', 'By wallet', undefined], ['bar', 'At the counter', undefined]]);
      expect(series().map(part => part['data'])).toEqual([[0, 0, 0, 25, 37.5, 0], [0, 0, 0, 0, 25, 12.5]]);
      expect(colours()).toEqual([WALLET_COLOUR, COUNTER_COLOUR]);
      expect(series().map(part => [(part['label'] as Plain)['show'], (part['label'] as Plain)['position']])).toEqual([[true, 'right'], [true, 'right']]);
      expect(summary()).toBe(STACKED_WORDS);
      expect(legend()).toEqual(['By wallet', 'At the counter']);
    });

    // Today's and the day report's pair of forms does the same: a form is another shape of the numbers, never a turned chart,
    // and on a phone every month keeps a row with its name (as columns, six months showed two names).
    it('given the months, when the form goes from Stacked to Side by side, then the chart is not turned: the months stay down the side, oldest on top', async () => {
      await open();
      const stacked = [axis('yAxis')['type'], axis('yAxis')['data'], axis('yAxis')['inverse'], axis('xAxis')['type']];

      await choose('side-by-side');

      expect(stacked).toEqual(['category', MONTH_NAMES, true, 'value']);
      expect([axis('yAxis')['type'], axis('yAxis')['data'], axis('yAxis')['inverse'], axis('xAxis')['type']]).toEqual(stacked);
    });

    it('given the months, when Line is chosen, then each month\'s total is one line in the first tone, with no legend', async () => {
      await open();

      await choose('line');

      expect(checked()).toEqual(['line']);
      expect(series().map(part => [part['type'], part['name'], part['data']])).toEqual([['line', 'Total', [0, 0, 0, 25, 62.5, 12.5]]]);
      expect(colours()).toEqual([WALLET_COLOUR]);
      expect([axis('xAxis')['type'], axis('xAxis')['data']]).toEqual(['category', MONTH_NAMES]);
      expect(summary()).toBe(LINE_WORDS);
      expect(legend()).toEqual([]);
    });

    it('given another form chosen, when the table is read, then its numbers are the same', async () => {
      await open();
      const before = rows('data-months');

      await choose('line');

      expect(rows('data-months')).toEqual(before);
    });

    it('given Line chosen, when the choice is kept, then it is remembered under the chart\'s own name, and Stacked again forgets it', async () => {
      await open();

      await choose('line');
      const kept = localStorage.getItem(CHART_KEY_PREFIX + SPENDING_CHART_ID);
      await choose('stacked');

      expect(SPENDING_CHART_ID).toBe('spending-months');
      expect(kept).toBe('line');
      expect(localStorage.getItem('cc.chart.spending-months')).toBeNull();
    });

    it('given Side by side remembered from an earlier visit, when the page opens, then the chart is drawn so', async () => {
      localStorage.setItem('cc.chart.spending-months', 'side-by-side');

      await open();

      expect(checked()).toEqual(['side-by-side']);
      expect(series().map(part => part['stack'])).toEqual([undefined, undefined]);
    });

    it('given a period of one month, when shown, then Line is not offered: one month is a dot, not a line', async () => {
      await open(spending({ months: [{ month: '2026-11', total: 12.5, wallet: 0, atCounter: 12.5, orders: 1 }] }));

      expect(offered()).toEqual(['stacked', 'side-by-side']);
      expect(summary()).toBe('Paid per month: Nov 2026: by wallet 0, at the counter 12.5.');
    });

    it('given Line remembered, when a period of one month is shown, then the default form shows, quietly', async () => {
      localStorage.setItem('cc.chart.spending-months', 'line');

      await open(spending({ months: [{ month: '2026-11', total: 12.5, wallet: 0, atCounter: 12.5, orders: 1 }] }));

      expect(checked()).toEqual(['stacked']);
      expect(series().map(part => part['type'])).toEqual(['bar', 'bar']);
      expect(alert()).toBeNull();
    });
  });

  describe('a period with no order counted', () => {
    it('given no order and every month sent as zeros, when shown, then one empty box replaces the tiles, the chart and the tables', async () => {
      await open(nothingPaid());

      expect(words(emptyBox()!)).toBe('Nothing paid in this period. No lunch you paid for falls between these dates. '
        + 'A lunch ordered for a later day counts on that day: move the last day forward to see it.');
      expect(all('cc-kpi, cc-chart, table, section, cc-chart-choice')).toEqual([]);
      expect(loadingBox()).toBeNull();
      expect(alert()).toBeNull();
    });

    it('given the empty box, when shown, then the form stays with its dates, ready for other dates', async () => {
      await open(nothingPaid());

      expect([field('from').value, field('to').value]).toEqual([FROM, TO]);
      expect(button()).toEqual({ text: 'Show spending', disabled: false, waiting: null });
    });

    it('given the empty box, when a period with orders is shown, then the box gives way to the numbers', async () => {
      await open(nothingPaid());

      show('2026-09-01', '2026-11-02');
      spendingRequest('2026-09-01', '2026-11-02').flush(spending({ from: '2026-09-01' }));
      await render();

      expect(emptyBox()).toBeNull();
      expect(tile('total')).toEqual(['Paid in all', '100.00 RON', '100.00 RON']);
    });

    it('given numbers shown, when a period with no order is shown, then the empty box replaces them', async () => {
      await open();

      show('2025-01-01', '2025-01-31');
      spendingRequest('2025-01-01', '2025-01-31').flush(spending({ from: '2025-01-01', to: '2025-01-31', total: 0, wallet: 0, atCounter: 0, orders: 0, months: [zeros('2025-01')], topDishes: [] }));
      await render();

      expect(emptyBox()).not.toBeNull();
      expect(all('cc-kpi, cc-chart, table')).toEqual([]);
    });
  });

  describe('the period\'s form', () => {
    it('given the form, when shown, then it has a first day, a last day and one button', async () => {
      await open();

      expect(all('form[data-spending-period] cc-field').map(words)).toEqual(['From', 'To']);
      expect([field('from').type, field('to').type]).toEqual(['date', 'date']);
      expect(all('form[data-spending-period] button').map(words)).toEqual(['Show spending']);
    });

    const missing: [string, string, string, boolean][] = [
      ['no first day', '', '2026-11-02', true],
      ['no last day', '2026-06-01', '', true],
      ['neither day', '', '', true],
      ['both days', '2026-10-01', '2026-10-31', false]
    ];
    for (const [what, from, to, disabled] of missing) {
      it(`given ${what}, when the form is shown, then Show spending is ${disabled ? 'disabled' : 'enabled'}`, async () => {
        await open();

        type('from', from);
        type('to', to);

        expect(submit().disabled).toBe(disabled);
      });
    }

    it('given other dates, when Show spending is pressed, then that period is asked for, the button waits without being disabled, and its answer replaces the numbers', async () => {
      await open();

      show('2026-10-01', '2026-10-31');
      const request = spendingRequest('2026-10-01', '2026-10-31');
      const waiting = button();
      request.flush(spending({
        from: '2026-10-01', to: '2026-10-31', total: 62.5, wallet: 37.5, atCounter: 25, orders: 2,
        months: [{ month: '2026-10', total: 62.5, wallet: 37.5, atCounter: 25, orders: 2 }]
      }));
      await render();

      expect(waiting).toEqual({ text: 'Loading', disabled: false, waiting: 'true' });
      expect(tile('total')).toEqual(['Paid in all', '62.50 RON', '62.50 RON']);
      expect(tile('average')).toEqual(['Average per order', '31.25 RON', '31.25 RON']);
      expect(rows('data-months')).toEqual([['Oct 2026', '62.50 RON', '37.50 RON', '25.00 RON', '2']]);
      expect(button()).toEqual({ text: 'Show spending', disabled: false, waiting: null });
    });

    // A disabled button drops the focus onto the page; this one stays to be pressed again for the next period.
    it('given the button pressed from the keyboard, when its request runs and is answered, then the focus never leaves the button', async () => {
      await open();
      type('from', '2026-10-01');
      submit().focus();

      submit().click();
      fixture.detectChanges();
      const during = { focused: document.activeElement === submit(), ...button() };
      spendingRequest('2026-10-01', TO).flush(spending({ from: '2026-10-01' }));
      await render();

      expect(during).toEqual({ focused: true, text: 'Loading', disabled: false, waiting: 'true' });
      expect(document.activeElement).toBe(submit());
      expect(button()).toEqual({ text: 'Show spending', disabled: false, waiting: null });
    });

    it('given a day missing, when the form is sent anyway (Enter in a field), then nothing is asked', async () => {
      await open();
      type('to', '');

      form().dispatchEvent(new Event('submit'));
      fixture.detectChanges();

      expect(http.match(r => r.url === '/api/v1/me/spending')).toEqual([]);
      expect(submit().textContent!.trim()).toBe('Show spending');
    });

    it('given a period on its way, when the form is sent again, then it is not asked twice', async () => {
      await open();
      show('2026-10-01', '2026-10-31');

      form().dispatchEvent(new Event('submit'));
      const requests = http.match(r => r.url === '/api/v1/me/spending');
      requests[0].flush(spending());
      await render();

      expect(requests).toHaveLength(1);
    });
  });

  describe('when the API refuses or fails', () => {
    const refusals: [string, number, string | undefined, string][] = [
      ['Spending.PeriodRequired', 400, undefined, 'Enter the first and the last day of the period.'],
      ['Spending.InvalidPeriod', 400, undefined, 'The period’s first day must be on or before its last day.'],
      ['Spending.PeriodTooLong', 400, 'The period cannot exceed 366 days.', 'Your spending shows at most 366 days at a time. Pick a shorter period.'],
      ['Auth.Forbidden', 403, undefined, 'Your account cannot do this. Sign in with an account that can.']
    ];
    for (const [code, status, detail, message] of refusals) {
      it(`given ${code} (${status}), when a period is asked for, then the banner says "${message}"`, async () => {
        await open();
        const refused = problem(code, status, detail);

        show('2026-11-02', '2025-11-01');
        spendingRequest('2026-11-02', '2025-11-01').flush(refused.body, refused.init);
        await render();

        expect(alert()!.textContent!.trim()).toBe(message);
      });
    }

    it('given a refusal, when shown, then the banner is in the page\'s live region, the last numbers go and the form waits for other dates', async () => {
      await open();
      const region = page().querySelector('main > [aria-live="polite"]')!;
      const refused = problem('Spending.InvalidPeriod', 400);

      show('2026-11-02', '2026-06-01');
      spendingRequest('2026-11-02', '2026-06-01').flush(refused.body, refused.init);
      await render();

      expect(region.querySelector('[role="alert"]')).toBe(alert());
      expect(all('cc-kpi, cc-chart, table')).toEqual([]);
      expect([emptyBox(), loadingBox()]).toEqual([null, null]);
      expect([field('from').value, field('to').value]).toEqual(['2026-11-02', '2026-06-01']);
      expect(button()).toEqual({ text: 'Show spending', disabled: false, waiting: null });
    });

    it('given the first read refused, when the page opens, then the banner shows instead of the loading box', async () => {
      const refused = problem('Auth.Forbidden', 403);

      http.expectOne('/api/v1/canteen/settings').flush(settings());
      spendingRequest(FROM, TO).flush(refused.body, refused.init);
      await render();

      expect(alert()!.textContent!.trim()).toBe('Your account cannot do this. Sign in with an account that can.');
      expect(loadingBox()).toBeNull();
    });

    it('given the server cannot be reached, when a period is asked for, then the banner says so', async () => {
      http.expectOne('/api/v1/canteen/settings').flush(settings());

      spendingRequest(FROM, TO).error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown Error' });
      await render();

      expect(alert()!.textContent!.trim()).toBe('The canteen server is not reachable. Is the API running?');
      expect(loadingBox()).toBeNull();
    });

    it('given a failure that says nothing, when a period is asked for, then the banner is the page\'s own message', async () => {
      http.expectOne('/api/v1/canteen/settings').flush(settings());

      spendingRequest(FROM, TO).flush(null, { status: 500, statusText: 'Error' });
      await render();

      expect(alert()!.textContent!.trim()).toBe('Your spending could not be loaded. Please try again.');
    });

    it('given a banner shown, when another period is answered, then the banner goes and the numbers show', async () => {
      const refused = problem('Spending.InvalidPeriod', 400);
      http.expectOne('/api/v1/canteen/settings').flush(settings());
      spendingRequest(FROM, TO).flush(refused.body, refused.init);
      await render();

      show('2026-06-01', '2026-11-02');
      const gone = alert() === null;
      spendingRequest('2026-06-01', '2026-11-02').flush(spending());
      await render();

      expect(gone).toBe(true);
      expect(alert()).toBeNull();
      expect(tile('orders')).toEqual(['Orders', '4', '4']);
    });
  });

  describe('without the canteen\'s clock', () => {
    const failSettings = async () => {
      http.expectOne('/api/v1/canteen/settings').flush(null, { status: 500, statusText: 'Error' });
      await render();
    };

    it('given the settings fail, when opened, then it says so, asks for no spending and stops loading', async () => {
      await failSettings();

      expect(alert()!.textContent!.trim()).toBe('The canteen settings could not be loaded.');
      expect(loadingBox()).toBeNull();
      expect([field('from').value, field('to').value]).toEqual(['', '']);
      expect(button()).toEqual({ text: 'Show spending', disabled: true, waiting: null });
    });

    it('given the settings refused with a code, when opened, then the banner is that code\'s message', async () => {
      const refused = problem('Auth.SignInRequired', 401);

      http.expectOne('/api/v1/canteen/settings').flush(refused.body, refused.init);
      await render();

      expect(alert()!.textContent!.trim()).toBe('Your sign-in has ended. Sign in again to continue.');
    });

    it('given the settings failed, when both dates are typed and sent, then that period is asked for and shown', async () => {
      await failSettings();

      show('2026-10-01', '2026-10-31');
      spendingRequest('2026-10-01', '2026-10-31').flush(spending({ from: '2026-10-01', to: '2026-10-31' }));
      await render();

      expect(alert()).toBeNull();
      expect(tile('total')).toEqual(['Paid in all', '100.00 RON', '100.00 RON']);
    });
  });

  describe('leaving the page (MIN-04)', () => {
    it('given the clock still on its way, when the page is left, then its request is cancelled', () => {
      const request = http.expectOne('/api/v1/canteen/settings');

      fixture.destroy();

      expect(request.cancelled).toBe(true);
    });

    it('given the first period still loading, when the page is left, then its request is cancelled', () => {
      http.expectOne('/api/v1/canteen/settings').flush(settings());
      const request = spendingRequest(FROM, TO);

      fixture.destroy();

      expect(request.cancelled).toBe(true);
    });

    it('given another period still loading, when the page is left, then its request is cancelled', async () => {
      await open();
      show('2026-10-01', '2026-10-31');
      const request = spendingRequest('2026-10-01', '2026-10-31');

      fixture.destroy();

      expect(request.cancelled).toBe(true);
    });
  });
});

describe('averagePerOrder', () => {
  const cases: [number, number, number][] = [
    [100, 4, 25], [100, 3, 33.33], [200, 3, 66.67], [37.75, 3, 12.58], [12.5, 1, 12.5], [0.05, 2, 0.03], [0, 3, 0], [0, 0, 0], [25, 0, 0],
    // Half a cent rounds up, whatever the division is in binary: 4.35 / 2 is 2.17499…, 1.15 / 2 is 0.57499…, 2.01 / 2 is 1.00499….
    [4.35, 2, 2.18], [1.15, 2, 0.58], [2.01, 2, 1.01], [2.05, 2, 1.03], [8.35, 2, 4.18], [0.29, 1, 0.29]
  ];
  for (const [total, orders, expected] of cases) {
    it(`given ${total} RON over ${orders} order(s), when averaging, then it is ${expected} to the cent, never a division by zero`, () => {
      const average = averagePerOrder(total, orders);

      expect(average).toBe(expected);
    });
  }
});
