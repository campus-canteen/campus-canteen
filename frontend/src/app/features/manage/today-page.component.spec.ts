import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { TODAY_REFRESH_MS, TodayPageComponent } from './today-page.component';
import { CanteenSettings, DailyReport, Product } from '../../core/models/api.models';
import { CHART_FACTORY, ChartHandle } from '../../shared/ui/charts/echarts';
import { problem, product, report, settings } from '../../../testing/api-fakes';

const SOUP = '0195d000-0000-7000-8000-000000000001';
const PASTA = '0195d000-0000-7000-8000-000000000002';

// The manager's today as a dashboard (UI2): KPI tiles, the status split, portions per dish and the windows as charts
// with their numbers in tables, the window now marked from the API's clock, and a quiet refresh every minute.
describe('TodayPageComponent', () => {
  let fixture: ComponentFixture<TodayPageComponent>;
  let http: HttpTestingController;
  const text = () => fixture.nativeElement.textContent as string;
  /** An element's text as read aloud: every piece of text separated by a space. */
  const words = (element: Element) => {
    const walker = element.ownerDocument.createTreeWalker(element, NodeFilter.SHOW_TEXT);
    const parts: string[] = [];
    while (walker.nextNode()) parts.push(walker.currentNode.textContent!.trim());
    return parts.filter(Boolean).join(' ');
  };
  const all = (selector: string) => Array.from(fixture.nativeElement.querySelectorAll(selector) as NodeListOf<HTMLElement>);
  const kpis = () => all('cc-kpi').map(kpi => `${kpi.querySelector('p')!.textContent!.trim()} ${words(kpi.querySelector('[data-kpi-value]')!.parentElement!).replace(/^(\d+) \1/, '$1')}`);
  const summaries = () => all('cc-chart [role="img"]').map(chart => chart.getAttribute('aria-label'));
  const rows = (table: string) => all(`table[${table}] tbody tr`).map(words);
  const button = (name: string) => all('button').find(b => b.textContent!.includes(name)) as HTMLButtonElement;
  const products: Product[] = [product({ id: SOUP, name: 'Tomato soup', category: 'Soup' }), product({ id: PASTA, name: 'Pasta', category: 'Main', price: 22 })];
  const today = report({
    date: '2026-11-02', portionsTotal: 30, portionsOrdered: 12, toCollect: 7, pickedUp: 4, noShow: 1, turnedAway: 0,
    dishes: [
      { menuItemId: PASTA, name: 'Pasta', portionsTotal: 10, portionsLeft: 0, portionsOrdered: 10, toCollect: 6, pickedUp: 3, noShow: 1, turnedAway: 0 },
      { menuItemId: SOUP, name: 'Tomato soup', portionsTotal: 20, portionsLeft: 18, portionsOrdered: 2, toCollect: 1, pickedUp: 1, noShow: 0, turnedAway: 0 }
    ],
    slots: [{ start: '12:15:00', end: '12:30:00', capacity: 20, booked: 3 }, { start: '12:00:00', end: '12:15:00', capacity: 20, booked: 20 }]
  });
  const answer = async (dailyReport: DailyReport | ReturnType<typeof problem>, clock: Partial<CanteenSettings> = {}) => {
    http.expectOne('/api/v1/canteen/settings').flush(settings({ today: '2026-11-02', ...clock }));
    const request = http.expectOne(r => r.url === '/api/v1/reports/daily');
    expect(request.request.params.get('date')).toBe('2026-11-02');
    if ('init' in dailyReport) request.flush(dailyReport.body, dailyReport.init);
    else request.flush(dailyReport);
    http.match('/api/v1/menu-items').forEach(r => { if (!r.cancelled) r.flush({ items: products }); });
    await fixture.whenStable();
  };

  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['setInterval', 'clearInterval'] });
    const fake: ChartHandle = { setOption: () => {}, resize: () => {}, dispose: () => {} } as unknown as ChartHandle;
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: CHART_FACTORY, useValue: () => fake }]
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(TodayPageComponent);
  });

  afterEach(() => {
    http.verify();
    vi.useRealTimers();
  });

  it('given today open, when loaded, then it names the day and the time left to order from the API\'s clock', async () => {
    await answer(today);

    expect(text()).toContain('Mon 2 Nov');
    expect(text()).toContain('Students can order for another 30 min, until 10:00.');
  });

  it('given today closed, when loaded, then it says ordering closed at the cutoff', async () => {
    await answer(today, { todayOrdersClosed: true });

    expect(text()).toContain('Ordering for today closed at 10:00.');
  });

  it('given today\'s report, when loaded, then the KPI tiles show its numbers', async () => {
    await answer({ ...today, turnedAway: 2 });

    expect(kpis()).toEqual(['Ordered 12 of 30', 'To collect 7', 'Picked up 4', 'No-show 1', 'Turned away 2']);
  });

  it('given today\'s report, when loaded, then the status split charts every portion cooked by where it stands', async () => {
    await answer(today);

    expect(summaries()[0]).toBe('Portions cooked today: Cooked: picked up 4, to collect 7, no-show 1, left 18.');
  });

  it('given the report loaded, when shown, then it says when, by the API\'s clock, and that it refreshes itself', async () => {
    await answer(today, { nowLocal: '10:42:17' });

    expect(words(fixture.nativeElement.querySelector('[data-updated]'))).toBe('Updated 10:42 , refreshes every minute');
  });

  it('given a sold-out dish, when loaded, then it is named as sold out, in the chart and in its row', async () => {
    await answer(today);

    expect(text()).toContain('Sold out: Pasta.');
    expect(summaries()[1]).toBe('Portions per dish: Tomato soup: ordered 2, left 18; Pasta (sold out): ordered 10, left 0.');
    expect(rows('data-dishes')).toEqual(['Tomato soup Soup 2 18 20', 'Pasta Main Sold out 10 0 10']);
  });

  it('given no dish sold out, when loaded, then it says none has', async () => {
    await answer({ ...today, dishes: [today.dishes[1]] });

    expect(text()).toContain('No dish has sold out.');
    expect(text()).not.toContain('Turned away:');
  });

  it('given students turned away sold out, when loaded, then the portions show with each dish that turned them away, by name', async () => {
    await answer({
      ...today,
      turnedAway: 12,
      dishes: [{ ...today.dishes[0], turnedAway: 11 }, { ...today.dishes[1], turnedAway: 1 }]
    });

    expect(text()).toContain('Turned away: 12 portions students asked for when too few were left. Pasta: 11, Tomato soup: 1.');
  });

  it('given one portion turned away, when loaded, then it says portion, not portions', async () => {
    await answer({ ...today, turnedAway: 1, dishes: [{ ...today.dishes[0], turnedAway: 1 }, today.dishes[1]] });

    expect(text()).toContain('Turned away: 1 portion students asked for when too few were left. Pasta: 1.');
  });

  it('given today\'s windows, when loaded before pickup, then each shows its bookings of its places by start time, none marked now', async () => {
    await answer(today);

    expect(rows('data-windows')).toEqual(['12:00 to 12:15 Full, 20 20', '12:15 to 12:30 3 20']);
    expect(summaries()[2]).toBe('Orders booked per pickup window: 12:00 20 of 20, 12:15 3 of 20.');
    expect(all('table[data-windows] tr[aria-current]')).toHaveLength(0);
  });

  it('given the API\'s clock inside a window, when loaded, then that window is marked now', async () => {
    await answer(today, { nowLocal: '12:20:00', todayOrdersClosed: true });

    const marked = all('table[data-windows] tr[aria-current="time"]');
    expect(marked.map(words)).toEqual(['12:15 to 12:30 Now 3 20']);
    expect(all('cc-chart [data-legend] li').map(words)).toContain('Window now');
  });

  it('given a menu without windows, when loaded, then it says so instead of a chart', async () => {
    await answer({ ...today, slots: [] });

    expect(text()).toContain('Today’s menu has no pickup windows.');
    expect(all('table[data-windows]')).toHaveLength(0);
  });

  it('given a dish missing from the dish list, when loaded, then it still shows under Other with the report\'s name', async () => {
    await answer({ ...today, dishes: [{ ...today.dishes[0], menuItemId: '0195d000-0000-7000-8000-00000000beef', name: 'Old stew' }] });

    expect(rows('data-dishes')).toEqual(['Old stew Other Sold out 10 0 10']);
  });

  it('given dishes the report names no name for, when loaded, then the dish list\'s name serves, else Unnamed dish, sold out by name', async () => {
    await answer({
      ...today,
      turnedAway: 2,
      dishes: [
        { ...today.dishes[1], name: null, menuItemId: '0195d000-0000-7000-8000-00000000beef', portionsLeft: 0, turnedAway: 2 },
        { ...today.dishes[0], name: null }
      ]
    });

    expect(text()).toContain('Sold out: Pasta, Unnamed dish.');
    expect(text()).toContain('Unnamed dish: 2.');
  });

  it('given no menu today, when loaded, then it says so and links to Menus', async () => {
    await answer(problem('DailyMenu.NotFound', 404));

    expect(text()).toContain('No menu is published for today.');
    expect(fixture.nativeElement.querySelector('a[href="/manage/menus"]').textContent).toContain('Go to Menus');
  });

  it('given the report fails, when loaded, then the API\'s message shows', async () => {
    await answer(problem('Auth.Forbidden', 403));

    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain('Your account cannot do this.');
  });

  it('given the settings fail, when loaded, then it says so and asks nothing else', async () => {
    http.expectOne('/api/v1/canteen/settings').flush(problem('X', 500, '').body, problem('X', 500, '').init);
    await fixture.whenStable();

    expect(text()).toContain('The canteen settings could not be loaded. Try Refresh.');
  });

  it('given the page shown, when Refresh is pressed, then it asks the API again and says it is refreshing meanwhile', async () => {
    await answer(today);

    button('Refresh').click();
    fixture.detectChanges();
    expect(button('Refreshing').disabled).toBe(true);
    await answer({ ...today, portionsOrdered: 13 });

    expect(kpis()[0]).toBe('Ordered 13 of 30');
    expect(button('Refresh').disabled).toBe(false);
  });

  it('given the page open, when a minute passes, then it asks the API again quietly', async () => {
    await answer(today);

    vi.advanceTimersByTime(TODAY_REFRESH_MS);
    fixture.detectChanges();
    expect(button('Refresh').textContent).toContain('Refresh');
    expect(button('Refresh').disabled).toBe(false);
    await answer({ ...today, pickedUp: 5, toCollect: 6 }, { nowLocal: '09:31:00' });

    expect(kpis()[2]).toBe('Picked up 5');
    expect(words(fixture.nativeElement.querySelector('[data-updated]'))).toBe('Updated 09:31 , refreshes every minute');
  });

  it('given a refresh still running, when the minute comes, then no second one starts', async () => {
    await answer(today);
    button('Refresh').click();

    vi.advanceTimersByTime(TODAY_REFRESH_MS);

    await answer(today);
  });

  it('given numbers shown, when a refresh fails, then they stay under the message', async () => {
    await answer(today);

    vi.advanceTimersByTime(TODAY_REFRESH_MS);
    await answer(problem('X', 500, ''));

    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain('Today’s orders could not be loaded. Try Refresh.');
    expect(kpis()[0]).toBe('Ordered 12 of 30');
  });

  it('given an error shown, when the next refresh succeeds, then the error goes', async () => {
    await answer(today);
    vi.advanceTimersByTime(TODAY_REFRESH_MS);
    await answer(problem('X', 500, ''));

    vi.advanceTimersByTime(TODAY_REFRESH_MS);
    await answer(today);

    expect(fixture.nativeElement.querySelector('[role="alert"]')).toBeNull();
  });

  it('given the page closed, when a minute passes, then it asks nothing more', async () => {
    await answer(today);

    fixture.destroy();
    vi.advanceTimersByTime(TODAY_REFRESH_MS);

    http.expectNone('/api/v1/canteen/settings');
  });
});
